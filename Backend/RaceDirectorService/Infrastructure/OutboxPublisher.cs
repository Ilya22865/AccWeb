using Confluent.Kafka;
using Microsoft.EntityFrameworkCore;
using RaceDirectorService.Data;
using Shared.Kafka;
using Shared.Observability;

namespace RaceDirectorService.Infrastructure;

/// <summary>
/// Фоновый воркер: публикует неотправленные OutboxMessages в Kafka.
/// Пачка блокируется через FOR UPDATE SKIP LOCKED, чтобы несколько реплик
/// не отправили одно и то же сообщение. После MaxAttempts сообщение
/// помечается DeadLetteredAt и остаётся в таблице для разбора.
/// </summary>
public class OutboxPublisher(
    IServiceScopeFactory scopeFactory,
    KafkaConnection kafka,
    ILogger<OutboxPublisher> logger
) : BackgroundService
{
    private const int BatchSize = 100;
    private const int MaxAttempts = 10;
    private static readonly TimeSpan PollInterval = TimeSpan.FromSeconds(2);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        foreach (var topic in new[] { KafkaTopics.RaceFinished, KafkaTopics.RaceCancelled })
            await kafka.EnsureTopicExistsAsync(topic, ct: stoppingToken);

        using var producer = kafka.CreateProducer();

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
                logger.LogError(ex, "Ошибка при обработке outbox");
            }

            try
            {
                await Task.Delay(PollInterval, stoppingToken);
            }
            catch (OperationCanceledException)
            {
                break;
            }
        }
    }

    private async Task ProcessBatchAsync(IProducer<Null, string> producer, CancellationToken ct)
    {
        using var scope = scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        await using var tx = await db.Database.BeginTransactionAsync(ct);

        // Старые «зависшие» сообщения, у которых уже исчерпан лимит, закрываем без публикации.
        var exhausted = await db
            .OutboxMessages.Where(m =>
                m.PublishedAt == null && m.DeadLetteredAt == null && m.AttemptCount >= MaxAttempts
            )
            .ToListAsync(ct);
        foreach (var msg in exhausted)
        {
            msg.DeadLetteredAt = DateTime.UtcNow;
            AccWebMetrics.OutboxDeadLettered.Add(1);
            logger.LogError(
                "Outbox Id={Id} исчерпал {Max} попыток и перемещён в dead-letter",
                msg.Id,
                MaxAttempts
            );
        }
        if (exhausted.Count > 0)
            await db.SaveChangesAsync(ct);

        var messages = await db
            .OutboxMessages.FromSqlRaw(
                """
                SELECT * FROM "OutboxMessages"
                WHERE "PublishedAt" IS NULL
                  AND "DeadLetteredAt" IS NULL
                  AND "AttemptCount" < {0}
                ORDER BY "Id"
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
                var delivery = await producer.ProduceAsync(
                    msg.Topic,
                    new Message<Null, string> { Value = msg.Payload },
                    ct
                );

                if (delivery.Status == PersistenceStatus.Persisted)
                {
                    msg.PublishedAt = DateTime.UtcNow;
                    msg.LastError = null;
                    AccWebMetrics.OutboxPublished.Add(1);
                }
                else
                {
                    msg.AttemptCount++;
                    msg.LastError = $"Broker status: {delivery.Status}";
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
                    logger.LogError(
                        ex,
                        "Outbox Id={Id} исчерпал {Max} попыток и перемещён в dead-letter",
                        msg.Id,
                        MaxAttempts
                    );
                    continue;
                }

                logger.LogWarning(ex, "Не удалось опубликовать outbox Id={Id}", msg.Id);
                AccWebMetrics.OutboxFailed.Add(1);
                // Порядок важен (cancel после finish и т.п.): останавливаем пачку на первой ошибке.
                break;
            }
        }

        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
    }
}
