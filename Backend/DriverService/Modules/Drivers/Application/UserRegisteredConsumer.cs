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

        var exists = await db.Drivers.AnyAsync(d => d.AuthUserId == @event.AuthUserId, ct);
        if (exists)
        {
            Logger.LogInformation("Профиль для AuthUserId={AuthUserId} уже есть — пропускаю повтор", @event.AuthUserId);
            return;
        }

        db.Drivers.Add(
            Driver.Create(@event.AuthUserId, @event.SteamId, @event.NickName, @event.AvatarUrl)
        );
        await db.SaveChangesAsync(ct);
    }
}