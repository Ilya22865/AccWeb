using System.Text.Json;
using Confluent.Kafka;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Shared.Observability;

namespace Shared.Kafka;

// Базовый фоновый сервис-консьюмер Kafka: подписка на топик, десериализация события,
// обработка с повторными попытками и отправкой в DLQ при исчерпании попыток.
public abstract class KafkaConsumerBase<TEvent> : BackgroundService
{
    private readonly KafkaConnection _kafka;

    // Принимает фабрику подключений Kafka и логгер для наследников.
    protected KafkaConsumerBase(KafkaConnection kafka, ILogger logger)
    {
        _kafka = kafka;
        Logger = logger;
    }

    // Логгер, доступный наследникам.
    protected ILogger Logger { get; }

    // Топик, который читает консьюмер.
    protected abstract string Topic { get; }

    // Идентификатор группы консьюмеров.
    protected abstract string GroupId { get; }

    // Топик DLQ для сообщений, которые не удалось обработать.
    protected abstract string DlqTopic { get; }

    // Максимальное число попыток обработки одного сообщения (по умолчанию 3).
    protected virtual int MaxAttempts => 3;

    // Обработка одного события; реализуется наследником.
    protected abstract Task HandleAsync(TEvent @event, CancellationToken ct);

    // Основной цикл: читает сообщения, обрабатывает их и коммитит оффсет.
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await _kafka.EnsureTopicExistsAsync(Topic, ct: stoppingToken);
        await _kafka.EnsureTopicExistsAsync(DlqTopic, ct: stoppingToken);

        using var consumer = _kafka.CreateConsumer(GroupId);
        consumer.Subscribe(Topic);

        while (!stoppingToken.IsCancellationRequested)
        {
            ConsumeResult<Null, string>? result;
            try
            {
                result = consumer.Consume(TimeSpan.FromSeconds(1));
            }
            catch (ConsumeException ex)
            {
                // Ошибка чтения (обычно брокер недоступен) — ждём и пробуем снова.
                Logger.LogError(ex, "Ошибка Kafka при чтении топика {Topic}", Topic);
                await Task.Delay(TimeSpan.FromSeconds(2), stoppingToken);
                continue;
            }

            if (result is null)
                continue;

            var outcome = await ProcessWithRetryAsync(result, stoppingToken);

            if (outcome == ProcessOutcome.NotHandled)
            {
                // Не смогли ни обработать, ни отложить — НЕ коммитим и прекращаем чтение,
                // иначе следующее успешное сообщение перепрыгнуло бы этот оффсет.
                Logger.LogError(
                    "Сообщение {Topic} offset={Offset} не обработано и не отложено — останавливаю консьюмер",
                    result.Topic,
                    result.Offset.Value
                );
                break;
            }

            consumer.Commit(result);
        }

        consumer.Close();
    }

    // Итог обработки сообщения: обработано или не обработано.
    private enum ProcessOutcome
    {
        Handled,
        NotHandled,
    }

    // Обрабатывает сообщение с экспоненциальной задержкой между попытками; при исчерпании — в DLQ.
    private async Task<ProcessOutcome> ProcessWithRetryAsync(
        ConsumeResult<Null, string> result,
        CancellationToken ct
    )
    {
        for (var attempt = 1; ; attempt++)
        {
            try
            {
                var @event =
                    JsonSerializer.Deserialize<TEvent>(result.Message.Value)
                    ?? throw new Exception("Failed to deserialize event");

                using var activity = AccWebMetrics.ActivitySource.StartActivity(
                    $"consume {Topic}"
                );
                activity?.SetTag("messaging.system", "kafka");
                activity?.SetTag("messaging.destination", Topic);

                await HandleAsync(@event, ct);
                AccWebMetrics.KafkaProcessed.Add(1);
                return ProcessOutcome.Handled;
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested)
            {
                // Приложение останавливается — не коммитим, перечитаем при старте.
                throw;
            }
            catch (Exception ex)
            {
                if (attempt >= MaxAttempts)
                {
                    Logger.LogError(
                        ex,
                        "Не удалось обработать {Topic} offset={Offset} за {Max} попыток — в DLQ",
                        result.Topic,
                        result.Offset.Value,
                        MaxAttempts
                    );

                    var parked = await TrySendToDlqAsync(result, ex, ct);
                    if (parked)
                        AccWebMetrics.KafkaDeadLettered.Add(1);
                    return parked ? ProcessOutcome.Handled : ProcessOutcome.NotHandled;
                }

                var delay = TimeSpan.FromSeconds(Math.Pow(2, attempt - 1));
                Logger.LogWarning(
                    ex,
                    "Попытка {Attempt}/{Max} для offset={Offset} не удалась, повтор через {Delay}с",
                    attempt,
                    MaxAttempts,
                    result.Offset.Value,
                    delay.TotalSeconds
                );

                await Task.Delay(delay, ct);
            }
        }
    }

    // Отправляет исходное сообщение и детали ошибки в DLQ; true при успешной отправке.
    private async Task<bool> TrySendToDlqAsync(
        ConsumeResult<Null, string> result,
        Exception error,
        CancellationToken ct
    )
    {
        try
        {
            await _kafka.EnsureTopicExistsAsync(DlqTopic, ct: ct);

            var envelope = JsonSerializer.Serialize(
                new
                {
                    sourceTopic = result.Topic,
                    partition = result.Partition.Value,
                    offset = result.Offset.Value,
                    error = error.Message,
                    failedAt = DateTime.UtcNow,
                    payload = result.Message.Value,
                }
            );

            using var producer = _kafka.CreateProducer();
            var delivery = await producer.ProduceAsync(
                DlqTopic,
                new Message<Null, string> { Value = envelope },
                ct
            );

            return delivery.Status == PersistenceStatus.Persisted;
        }
        catch (Exception ex)
        {
            Logger.LogError(ex, "Не удалось отправить сообщение в DLQ");
            return false;
        }
    }
}
