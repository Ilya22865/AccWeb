using DriverService.Data;
using DriverService.Models;
using Microsoft.EntityFrameworkCore;
using Shared.Events;
using Shared.Kafka;

namespace DriverService.Services;

/// <summary>
/// Слушает топик user.updated и синхронизирует Steam-ник/аватар в профиле пилота.
/// FullName (реальное имя) не трогается — оно пользовательское.
/// Толерантный upsert: если user.registered ещё не дошёл, профиль создаётся здесь,
/// чтобы апдейт не потерялся из-за кросс-топикового порядка.
/// </summary>
public class UserUpdatedConsumer : KafkaConsumerBase<UserUpdatedEvent>
{
    private readonly IServiceScopeFactory _scopeFactory;

    // Внедряет Kafka-подключение, фабрику scope и логгер.
    public UserUpdatedConsumer(
        KafkaConnection kafka,
        IServiceScopeFactory scopeFactory,
        ILogger<UserUpdatedConsumer> logger
    )
        : base(kafka, logger)
    {
        _scopeFactory = scopeFactory;
    }

    protected override string Topic => KafkaTopics.UserUpdated;
    protected override string GroupId => "driver-service.user-updated";
    protected override string DlqTopic => KafkaTopics.UserUpdatedDlq;

    // Обрабатывает событие: обновляет ник/аватар или создаёт профиль при отсутствии.
    protected override async Task HandleAsync(UserUpdatedEvent @event, CancellationToken ct)
    {
        using var scope = _scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        var driver = await db.Drivers.FirstOrDefaultAsync(
            d => d.AuthUserId == @event.AuthUserId,
            ct
        );

        if (driver is null)
        {
            db.Drivers.Add(
                new Driver
                {
                    AuthUserId = @event.AuthUserId,
                    SteamId = @event.SteamId,
                    NickName = @event.NickName,
                    AvatarUrl = @event.AvatarUrl,
                }
            );
        }
        else
        {
            driver.NickName = @event.NickName;
            driver.AvatarUrl = @event.AvatarUrl;
        }

        await db.SaveChangesAsync(ct);
    }
}
