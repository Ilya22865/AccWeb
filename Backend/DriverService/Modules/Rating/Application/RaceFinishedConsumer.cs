using DriverService.Modules.Drivers.Domain;
using DriverService.Modules.Drivers.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Shared.Events;
using Shared.Kafka;

namespace DriverService.Modules.Rating.Application;

public class RaceFinishedConsumer : KafkaConsumerBase<RaceFinishedEvent>
{
    private readonly IServiceScopeFactory _scopeFactory;

    public RaceFinishedConsumer(
        KafkaConnection kafka,
        IServiceScopeFactory scopeFactory,
        ILogger<RaceFinishedConsumer> logger)
        : base(kafka, logger)
    {
        _scopeFactory = scopeFactory;
    }

    protected override string Topic => KafkaTopics.RaceFinished;
    protected override string GroupId => "driver-service.race-finished";
    protected override string DlqTopic => KafkaTopics.RaceFinishedDlq;

    protected override async Task HandleAsync(RaceFinishedEvent @event, CancellationToken ct)
    {
        using var scope = _scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        foreach (var participant in @event.Participants)
        {
            var driver = await db.Drivers.FirstOrDefaultAsync(d => d.AuthUserId == participant.AuthUserId, ct);

            var rivalRatings = @event.Participants
                .Where(p => p.AuthUserId != participant.AuthUserId)
                .Select(p => p.Rating)
                .ToArray();

            if (driver is null)
            {
                // Профиля нет: событие user.registered потерялось или придёт позже.
                // Создать Driver здесь нельзя — неизвестны SteamId/NickName, а SteamId обязателен.
                Logger.LogWarning(
                    "Driver AuthUserId={AuthUserId} не найден — пропускаю участника гонки {RaceId}",
                    participant.AuthUserId,
                    @event.RaceId
                );
                continue;
            }

            var myRating = driver.Rating;
            var delta = CalculateRatingDelta(myRating, rivalRatings, participant.Position);

            driver.Rating += delta;
            driver.RacesCount++;
            if (participant.Position == 1) driver.WinsCount++;
            if (participant.Position <= 3) driver.PodiumsCount++;
            if (participant.Position <= 10) driver.TopTenCount++;

            db.RatingHistories.Add(new RatingHistory
            {
                DriverId = driver.Id,
                RaceId = @event.RaceId,
                Position = participant.Position,
                OldRating = myRating,
                NewRating = driver.Rating,
                RatingDelta = delta,
                CreatedAt = DateTime.UtcNow
            });
        }

        await db.SaveChangesAsync(ct);
    }

    private static int CalculateRatingDelta(int myRating, int[] rivalRatings, int actualPosition, int k = 25)
    {
        var pTarget = CalculatePTarget(myRating, rivalRatings);
        var delta = k * (pTarget - actualPosition);
        return (int)Math.Round(delta);
    }

    private static double CalculatePTarget(int myRating, int[] rivalRatings)
    {
        double sumE = 0;
        foreach (int rivalRating in rivalRatings)
        {
            double exp = (rivalRating - myRating) / 400.0;
            double eab = 1.0 / (1.0 + Math.Pow(10, exp));
            sumE += eab;
        }
        return rivalRatings.Length + 1 - sumE;
    }
}