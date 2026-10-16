using System.Text.Json;
using Confluent.Kafka;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Shared.Kafka;

/// <summary>
/// Общий каркас Kafka-консьюмера: чтение топика, ретраи с backoff, DLQ и ручной
/// коммит оффсета только после того, как сообщение доведено до конца
/// (обработано либо отложено в DLQ).
/// Наследник задаёт топик, группу, DLQ и бизнес-логику в <see cref="HandleAsync"/>.
/// </summary>
public abstract class KafkaConsumerBase<TEvent> : BackgroundService
{
    private readonly KafkaConnection _kafka;

    protected KafkaConsumerBase(KafkaConnection kafka, ILogger logger)
    {
        _kafka = kafka;
        Logger = logger;
    }

    /// <summary>Логгер наследника (чтобы логировать из бизнес-логики).</summary>
    protected ILogger Logger { get; }

    /// <summary>Топик, который слушаем.</summary>
    protected abstract string Topic { get; }

    /// <summary>Имя consumer group.</summary>
    protected abstract string GroupId { get; }

    /// <summary>Топик-карантин для сообщений, которые не удалось обработать.</summary>
    protected abstract string DlqTopic { get; }

    /// <summary>Сколько раз пробуем, прежде чем отправить сообщение в DLQ.</summary>
    protected virtual int MaxAttempts => 3;

    /// <summary>Бизнес-логика обработки одного события.</summary>
    protected abstract Task HandleAsync(TEvent @event, CancellationToken ct);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await _kafka.EnsureTopicExistsAsync(Topic, ct: stoppingToken);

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

    private enum ProcessOutcome
    {
        Handled,
        NotHandled,
    }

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

                await HandleAsync(@event, ct);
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
