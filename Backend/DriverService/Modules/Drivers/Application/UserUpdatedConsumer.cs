using DriverService.Modules.Drivers.Domain;
using DriverService.Modules.Drivers.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Shared.Events;
using Shared.Kafka;

namespace DriverService.Modules.Drivers.Application;

public class UserUpdatedConsumer : KafkaConsumerBase<UserUpdatedEvent>
{
    private readonly IServiceScopeFactory _scopeFactory;

    public UserUpdatedConsumer(
        KafkaConnection kafka,
        IServiceScopeFactory scopeFactory,
        ILogger<UserUpdatedConsumer> logger)
        : base(kafka, logger)
    {
        _scopeFactory = scopeFactory;
    }

    protected override string Topic => KafkaTopics.UserUpdated;
    protected override string GroupId => "driver-service.user-updated";
    protected override string DlqTopic => KafkaTopics.UserUpdatedDlq;

    protected override async Task HandleAsync(UserUpdatedEvent @event, CancellationToken ct)
    {
        using var scope = _scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        var driver = await db.Drivers.FirstOrDefaultAsync(d => d.AuthUserId == @event.AuthUserId, ct);

        if (driver is null)
        {
            db.Drivers.Add(
                Driver.Create(@event.AuthUserId, @event.SteamId, @event.NickName, @event.AvatarUrl)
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