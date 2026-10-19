using System.Text.Json;
using AuthService.Data;
using Confluent.Kafka;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Shared.Kafka;

namespace AuthService.Services;

// Фоновый воркер: читает OutboxMessages, публикует в Kafka, помечает как опубликованные.
public class OutboxPublisher : BackgroundService
{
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
        // Гарантируем, что топики существуют (в т.ч. DLQ для outbox, если добавим).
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
            catch (Exception ex)
            {
                _logger.LogError(ex, "Ошибка при обработке outbox");
            }

            await Task.Delay(_pollInterval, stoppingToken);
        }
    }

    private async Task ProcessBatchAsync(IProducer<Null, string> producer, CancellationToken ct)
    {
        using var scope = _scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        // Берём пачку неопубликованных сообщений (старые первыми).
        var messages = await db
            .OutboxMessages.Where(m => m.PublishedAt == null)
            .OrderBy(m => m.CreatedAt)
            .Take(100)
            .ToListAsync(ct);

        if (messages.Count == 0)
            return;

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
            catch (ProduceException<Null, string> ex)
            {
                msg.AttemptCount++;
                msg.LastError = ex.Message;
                _logger.LogWarning(
                    ex,
                    "Ошибка публикации outbox Id={Id}: {Error}",
                    msg.Id,
                    ex.Message
                );
            }
            catch (Exception ex)
            {
                msg.AttemptCount++;
                msg.LastError = ex.Message;
                _logger.LogError(ex, "Неожиданная ошибка публикации outbox Id={Id}", msg.Id);
            }
        }

        await db.SaveChangesAsync(ct);
    }
}
