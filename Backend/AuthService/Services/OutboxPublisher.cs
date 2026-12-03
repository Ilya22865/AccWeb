using AuthService.Data;
using Confluent.Kafka;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Shared.Kafka;
using Shared.Observability;

namespace AuthService.Services;

/// <summary>
/// Фоновый воркер: читает OutboxMessages, публикует в Kafka, помечает как опубликованные.
/// Использует FOR UPDATE SKIP LOCKED (несколько реплик не дублируют отправку) и
/// ограничение попыток: после MaxAttempts сообщение помечается DeadLetteredAt.
/// </summary>
public class OutboxPublisher : BackgroundService
{
    private const int BatchSize = 100;
    private const int MaxAttempts = 10;

    private readonly IServiceScopeFactory _scopeFactory;
    private readonly KafkaConnection _kafka;
    private readonly ILogger<OutboxPublisher> _logger;
    private readonly TimeSpan _pollInterval = TimeSpan.FromSeconds(2);

    public OutboxPublisher(
        IServiceScopeFactory scopeFactory,
        KafkaConnection kafka,
        ILogger<OutboxPublisher> logger
    )
    {
        _scopeFactory = scopeFactory;
        _kafka = kafka;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        foreach (var topic in new[] { KafkaTopics.UserRegistered, KafkaTopics.UserUpdated })
        {
            await _kafka.EnsureTopicExistsAsync(topic, ct: stoppingToken);
        }

        using var producer = _kafka.CreateProducer();

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await ProcessBatchAsync(producer, stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Ошибка при обработке outbox");
            }

            try
            {
                await Task.Delay(_pollInterval, stoppingToken);
            }
            catch (OperationCanceledException)
            {
                break;
            }
        }
    }

    private async Task ProcessBatchAsync(IProducer<Null, string> producer, CancellationToken ct)
    {
        using var scope = _scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        await using var tx = await db.Database.BeginTransactionAsync(ct);

        var exhausted = await db
            .OutboxMessages.Where(m =>
                m.PublishedAt == null && m.DeadLetteredAt == null && m.AttemptCount >= MaxAttempts
            )
            .ToListAsync(ct);
        foreach (var msg in exhausted)
        {
            msg.DeadLetteredAt = DateTime.UtcNow;
            AccWebMetrics.OutboxDeadLettered.Add(1);
            _logger.LogError(
                "Outbox Id={Id} исчерпал {Max} попыток и перемещён в dead-letter",
                msg.Id,
                MaxAttempts
            );
        }
        if (exhausted.Count > 0)
            await db.SaveChangesAsync(ct);

        // Берём пачку неопубликованных сообщений (старые первыми) и блокируем строки.
        var messages = await db
            .OutboxMessages.FromSqlRaw(
                """
                SELECT * FROM "OutboxMessages"
                WHERE "PublishedAt" IS NULL
                  AND "DeadLetteredAt" IS NULL
                  AND "AttemptCount" < {0}
                ORDER BY "CreatedAt", "Id"
                LIMIT {1}
                FOR UPDATE SKIP LOCKED
                """,
                MaxAttempts,
                BatchSize
            )
            .ToListAsync(ct);

        if (messages.Count == 0)
        {
            if (exhausted.Count > 0)
                await tx.CommitAsync(ct);
            else
                await tx.RollbackAsync(ct);
            return;
        }

        foreach (var msg in messages)
        {
            if (ct.IsCancellationRequested)
                break;

            try
            {
                var kafkaMessage = new Message<Null, string> { Value = msg.Payload };
                var delivery = await producer.ProduceAsync(msg.Topic, kafkaMessage, ct);

                if (delivery.Status == PersistenceStatus.Persisted)
                {
                    msg.PublishedAt = DateTime.UtcNow;
                    msg.LastError = null;
                    AccWebMetrics.OutboxPublished.Add(1);
                    _logger.LogDebug(
                        "Опубликовано outbox-сообщение Id={Id} в {Topic}",
                        msg.Id,
                        msg.Topic
                    );
                }
                else
                {
                    msg.AttemptCount++;
                    msg.LastError = $"Broker status: {delivery.Status}";
                    _logger.LogWarning(
                        "Outbox сообщение Id={Id} не сохранено брокером: {Status}",
                        msg.Id,
                        delivery.Status
                    );
                }
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                msg.AttemptCount++;
                msg.LastError = ex.Message.Length > 1000 ? ex.Message[..1000] : ex.Message;

                if (msg.AttemptCount >= MaxAttempts)
                {
                    msg.DeadLetteredAt = DateTime.UtcNow;
                    AccWebMetrics.OutboxDeadLettered.Add(1);
                    _logger.LogError(
                        ex,
                        "Outbox Id={Id} исчерпал {Max} попыток и перемещён в dead-letter",
                        msg.Id,
                        MaxAttempts
                    );
                    continue;
                }

                _logger.LogWarning(
                    ex,
                    "Ошибка публикации outbox Id={Id}: {Error}",
                    msg.Id,
                    ex.Message
                );
                AccWebMetrics.OutboxFailed.Add(1);
                // registered должен уйти раньше updated: останавливаем пачку до следующего poll.
                break;
            }
        }

        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
    }
}
