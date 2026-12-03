using DriverService.Modules.Drivers.Domain;
using DriverService.Modules.Drivers.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Shared.Events;
using Shared.Kafka;

namespace DriverService.Modules.Drivers.Application;

public class UserRegisteredConsumer : KafkaConsumerBase<UserRegisteredEvent>
{
    private readonly IServiceScopeFactory _scopeFactory;

    public UserRegisteredConsumer(
        KafkaConnection kafka,
        IServiceScopeFactory scopeFactory,
        ILogger<UserRegisteredConsumer> logger)
        : base(kafka, logger)
    {
        _scopeFactory = scopeFactory;
    }

    protected override string Topic => KafkaTopics.UserRegistered;
    protected override string GroupId => "driver-service.user-registered";
    protected override string DlqTopic => KafkaTopics.UserRegisteredDlq;

    protected override async Task HandleAsync(UserRegisteredEvent @event, CancellationToken ct)
    {
        using var scope = _scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        var driver = await db.Drivers.FirstOrDefaultAsync(
            d => d.AuthUserId == @event.AuthUserId,
            ct
        );

        if (driver is not null)
        {
            // Событие могло быть доставлено повторно или профиль уже создан заглушкой
            // из race.finished. Не трогаем рейтинг, но дозаполняем данные Steam.
            driver.ApplySteamProfile(@event.SteamId, @event.NickName, @event.AvatarUrl);
            await db.SaveChangesAsync(ct);
            Logger.LogInformation(
                "Профиль AuthUserId={AuthUserId} уже есть — обновлены данные Steam",
                @event.AuthUserId
            );
            return;
        }

        db.Drivers.Add(
            Driver.Create(@event.AuthUserId, @event.SteamId, @event.NickName, @event.AvatarUrl)
        );
        await db.SaveChangesAsync(ct);
    }
}