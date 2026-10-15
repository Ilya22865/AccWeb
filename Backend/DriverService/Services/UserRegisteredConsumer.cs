using System.Text.Json;
using Confluent.Kafka;
using DriverService.Data;
using DriverService.Models;
using Shared.Events;
using Shared.Kafka;

namespace DriverService.Services;

/// <summary>
/// Слушает топик user.registered и создаёт профиль пилота (Driver)
/// для каждого зарегистрированного пользователя.
/// </summary>
public class UserRegisteredConsumer : BackgroundService
{
    private readonly KafkaConnection _kafka;
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<UserRegisteredConsumer> _logger;

    public UserRegisteredConsumer(
        KafkaConnection kafka,
        IServiceScopeFactory scopeFactory,
        ILogger<UserRegisteredConsumer> logger)
    {
        _kafka = kafka;
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await _kafka.EnsureTopicExistsAsync(KafkaTopics.UserRegistered, ct: stoppingToken);

        using var consumer = _kafka.CreateConsumer("driver-service.user-registered");
        consumer.Subscribe(KafkaTopics.UserRegistered);

        // Kafka сама умеет переподключаться к брокеру, поэтому просто крутимся,
        // пока хост не остановится.
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                var result = consumer.Consume(TimeSpan.FromSeconds(1));
                if (result is null || result.IsPartitionEOF)
                    continue;

                await HandleAsync(result.Message.Value, stoppingToken);

                // Коммитим оффсет только после успешной обработки (at-least-once).
                consumer.Commit(result);
            }
            catch (ConsumeException ex)
            {
                _logger.LogError(ex, "Ошибка Kafka при чтении топика {Topic}", KafkaTopics.UserRegistered);
                await Task.Delay(TimeSpan.FromSeconds(2), stoppingToken);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Не удалось обработать сообщение user.registered");
            }
        }

        consumer.Close();
    }

    private async Task HandleAsync(string body, CancellationToken ct)
    {
        var @event = JsonSerializer.Deserialize<UserRegisteredEvent>(body)
            ?? throw new Exception("Failed to deserialize event");

        using var scope = _scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        db.Drivers.Add(new Driver
        {
            AuthUserId = @event.AuthUserId,
            SteamId = @event.SteamId,
            NickName = @event.NickName,
            AvatarUrl = @event.AvatarUrl
        });
        await db.SaveChangesAsync(ct);
    }
}