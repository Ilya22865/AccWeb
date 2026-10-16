using DriverService.Data;
using DriverService.Models;
using Microsoft.EntityFrameworkCore;
using Shared.Events;
using Shared.Kafka;

namespace DriverService.Services;

/// <summary>
/// Слушает топик user.registered и создаёт профиль пилота (Driver).
/// Идемпотентно: повторная доставка того же события не создаёт дубль.
/// </summary>
public class UserRegisteredConsumer : KafkaConsumerBase<UserRegisteredEvent>
{
    private readonly IServiceScopeFactory _scopeFactory;

    public UserRegisteredConsumer(
        KafkaConnection kafka,
        IServiceScopeFactory scopeFactory,
        ILogger<UserRegisteredConsumer> logger
    )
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

        var exists = await db.Drivers.AnyAsync(d => d.AuthUserId == @event.AuthUserId, ct);
        if (exists)
        {
            Logger.LogInformation(
                "Профиль для AuthUserId={AuthUserId} уже есть — пропускаю повтор",
                @event.AuthUserId
            );
            return;
        }

        db.Drivers.Add(
            new Driver
            {
                AuthUserId = @event.AuthUserId,
                SteamId = @event.SteamId,
                NickName = @event.NickName,
                AvatarUrl = @event.AvatarUrl,
            }
        );
        await db.SaveChangesAsync(ct);
    }
}
