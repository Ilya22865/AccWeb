using System.Text.Json;
using Confluent.Kafka;
using Shared.Events;
using Shared.Kafka;

namespace AuthService.Services;

public class EventPublisher : IEventPublisher
{
    private readonly IProducer<Null, string> _producer;
    private readonly ILogger<EventPublisher> _logger;

    public EventPublisher(KafkaConnection kafka, ILogger<EventPublisher> logger)
    {
        _producer = kafka.CreateProducer();
        _logger = logger;
    }

    public async Task PublishUserRegisteredAsync(UserRegisteredEvent @event)
    {
        var message = new Message<Null, string>
        {
            Value = JsonSerializer.Serialize(@event)
        };

        var deliveryResult = await _producer.ProduceAsync(KafkaTopics.UserRegistered, message);

        if (deliveryResult.Status != PersistenceStatus.Persisted)
        {
            _logger.LogWarning("Событие не сохранено брокером: {Status}", deliveryResult.Status);
            return;
        }

        _logger.LogInformation("Опубликовано событие {Topic} для пользователя {AuthUserId}",
            KafkaTopics.UserRegistered, @event.AuthUserId);
    }
}