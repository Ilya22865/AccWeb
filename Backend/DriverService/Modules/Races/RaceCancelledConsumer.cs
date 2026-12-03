using DriverService.Modules.Drivers.Infrastructure;
using DriverService.Modules.Notifications;
using Microsoft.EntityFrameworkCore;
using Shared.Events;
using Shared.Kafka;

namespace DriverService.Modules.Races;

/// <summary>Гонка отменена в RaceDirectorService — снимаем все заявки на неё.</summary>
public class RaceCancelledConsumer : KafkaConsumerBase<RaceCancelledEvent>
{
    private readonly IServiceScopeFactory _scopeFactory;

    public RaceCancelledConsumer(
        KafkaConnection kafka,
        IServiceScopeFactory scopeFactory,
        ILogger<RaceCancelledConsumer> logger
    )
        : base(kafka, logger)
    {
        _scopeFactory = scopeFactory;
    }

    protected override string Topic => KafkaTopics.RaceCancelled;
    protected override string GroupId => "driver-service.race-cancelled";
    protected override string DlqTopic => KafkaTopics.RaceCancelledDlq;

    // Идемпотентно: повторная доставка просто не найдёт заявок.
    protected override async Task HandleAsync(RaceCancelledEvent @event, CancellationToken ct)
    {
        using var scope = _scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        var drivers = await db
            .TeamEntryDrivers.Where(d => d.RaceId == @event.RaceId)
            .ToListAsync(ct);
        var entries = await db.TeamEntries.Where(e => e.RaceId == @event.RaceId).ToListAsync(ct);

        // Уведомляем каждого пилота один раз. При повторной доставке заявок уже нет — дублей не будет.
        foreach (var driverId in drivers.Select(d => d.DriverId).Distinct())
        {
            db.Notifications.Add(
                Notification.Create(
                    driverId,
                    NotificationType.RaceCancelled,
                    "Гонка отменена",
                    $"Гонка #{@event.RaceId} отменена, ваша заявка снята",
                    raceId: @event.RaceId
                )
            );
        }

        db.TeamEntryDrivers.RemoveRange(drivers);
        db.TeamEntries.RemoveRange(entries);
        await db.SaveChangesAsync(ct);

        Logger.LogInformation(
            "Гонка {RaceId} отменена: снято заявок {Count}",
            @event.RaceId,
            entries.Count
        );
    }
}
