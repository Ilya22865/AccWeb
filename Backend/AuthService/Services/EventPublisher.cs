using System.Text.Json;
using AuthService.Data;
using AuthService.Models;
using Microsoft.EntityFrameworkCore;
using Shared.Events;
using Shared.Kafka;

namespace AuthService.Services;

// Записывает события в outbox-таблицу (в том же DbContext, что и бизнес-данные).
// Сохранение (SaveChangesAsync) делает вызывающий код — так outbox попадает
// в ту же транзакцию, что и создание/обновление User.
// Публикация в Kafka происходит фоновым воркером OutboxPublisher.
public class EventPublisher : IEventPublisher
{
    private readonly AppDbContext _context;

    public EventPublisher(AppDbContext context)
    {
        _context = context;
    }

    public Task PublishUserRegisteredAsync(UserRegisteredEvent @event)
    {
        return WriteToOutboxAsync(KafkaTopics.UserRegistered, @event);
    }

    public Task PublishUserUpdatedAsync(UserUpdatedEvent @event)
    {
        return WriteToOutboxAsync(KafkaTopics.UserUpdated, @event);
    }

    private Task WriteToOutboxAsync<T>(string topic, T @event)
    {
        var payload = JsonSerializer.Serialize(@event);

        _context.OutboxMessages.Add(
            new OutboxMessage
            {
                Topic = topic,
                Payload = payload,
                CreatedAt = DateTime.UtcNow,
            }
        );

        return Task.CompletedTask;
    }
}
