using System.Text.Json;
using Confluent.Kafka;
using DriverService.Data;
using Microsoft.EntityFrameworkCore;
using Shared.Events;
using Shared.Kafka;

namespace DriverService.Services;

/// <summary>
/// Слушает топик user.updated и синхронизирует Steam-ник/аватар в профиле пилота.
/// FullName (реальное имя) не трогается — оно пользовательское.
/// </summary>
public class UserUpdatedConsumer : BackgroundService
{
    private readonly KafkaConnection _kafka;
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<UserUpdatedConsumer> _logger;

    public UserUpdatedConsumer(
        KafkaConnection kafka,
        IServiceScopeFactory scopeFactory,
        ILogger<UserUpdatedConsumer> logger)
    {
        _kafka = kafka;
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await _kafka.EnsureTopicExistsAsync(KafkaTopics.UserUpdated, ct: stoppingToken);

        using var consumer = _kafka.CreateConsumer("driver-service.user-updated");
        consumer.Subscribe(KafkaTopics.UserUpdated);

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
                _logger.LogError(ex, "Ошибка Kafka при чтении топика {Topic}", KafkaTopics.UserUpdated);
                await Task.Delay(TimeSpan.FromSeconds(2), stoppingToken);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Не удалось обработать сообщение user.updated");
            }
        }

        consumer.Close();
    }

    private async Task HandleAsync(string body, CancellationToken ct)
    {
        var @event = JsonSerializer.Deserialize<UserUpdatedEvent>(body)
            ?? throw new Exception("Failed to deserialize event");

        using var scope = _scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        var driver = await db.Drivers.FirstOrDefaultAsync(d => d.AuthUserId == @event.AuthUserId, ct);
        if (driver is null)
        {
            // Профиль ещё не создан (событие user.registered не дошло) — пропускаем.
            // На практике первый вход = регистрация, поэтому update приходит уже после.
            _logger.LogWarning(
                "Нет профиля пилота для AuthUserId={AuthUserId}, синхронизация пропущена",
                @event.AuthUserId);
            return;
        }

        driver.NickName = @event.NickName;
        driver.AvatarUrl = @event.AvatarUrl;
        await db.SaveChangesAsync(ct);
    }
}
