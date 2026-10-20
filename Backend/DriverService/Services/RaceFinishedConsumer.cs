using DriverService.Data;
using DriverService.Models;
using Microsoft.EntityFrameworkCore;
using Shared.Events;
using Shared.Kafka;

namespace DriverService.Services;

public class RaceFinishedConsumer : KafkaConsumerBase<RaceFinishedEvent>
{
    private readonly IServiceScopeFactory _scopeFactory;

    public RaceFinishedConsumer(
        KafkaConnection kafka,
        IServiceScopeFactory scopeFactory,
        ILogger<RaceFinishedConsumer> logger
    )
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
            var driver = await db.Drivers.FirstOrDefaultAsync(
                d => d.AuthUserId == participant.AuthUserId,
                ct
            );
            var rivalRatings = @event
                .Participants.Where(p => p.AuthUserId != participant.AuthUserId)
                .Select(p => p.Rating)
                .ToArray();
            if (driver is null)
            {
                var delta = CalculateNewRating(500, rivalRatings, participant.Position);

                driver = new Driver
                {
                    AuthUserId = participant.AuthUserId,
                    Rating = delta,
                    RacesCount = 1,
                    WinsCount = participant.Position == 1 ? 1 : 0,
                    PodiumsCount = participant.Position <= 3 ? 1 : 0,
                    TopTenCount = participant.Position <= 10 ? 1 : 0,
                };
                db.Drivers.Add(driver);
                await db.SaveChangesAsync(ct);

                db.RatingHistories.Add(
                    new RatingHistory
                    {
                        DriverId = driver.Id,
                        RaceId = @event.RaceId,
                        Position = participant.Position,
                        OldRating = 500,
                        NewRating = driver.Rating,
                        RatingDelta = delta,
                        CreatedAt = DateTime.UtcNow,
                    }
                );
            }
            else
            {
                var myRating = driver.Rating;

                var delta = CalculateNewRating(myRating, rivalRatings, participant.Position);
                driver.Rating += delta;
                driver.RacesCount++;
                if (participant.Position == 1)
                    driver.WinsCount++;
                if (participant.Position <= 3)
                    driver.PodiumsCount++;
                if (participant.Position <= 10)
                    driver.TopTenCount++;

                db.RatingHistories.Add(
                    new RatingHistory
                    {
                        DriverId = driver.Id,
                        RaceId = @event.RaceId,
                        Position = participant.Position,
                        OldRating = myRating,
                        NewRating = driver.Rating,
                        RatingDelta = delta,
                        CreatedAt = DateTime.UtcNow,
                    }
                );
            }
        }

        await db.SaveChangesAsync(ct);
    }

    private static double CalculatePtarget(int myRating, int[] rivalRatings)
    {
        double sumE = 0;
        foreach (int rivalRating in rivalRatings)
        {
            double exp = (rivalRating - myRating) / 400.0;
            double Eab = 1.0 / (1.0 + Math.Pow(10, exp));
            sumE += Eab;
        }
        return rivalRatings.Length + 1 - sumE;
    }

    private static int CalculateNewRating(
        int myRating,
        int[] rivalRatings,
        int actualPosition,
        int k = 25
    )
    {
        double pTarget = CalculatePtarget(myRating, rivalRatings);
        double delta = k * (pTarget - actualPosition);
        return (int)Math.Round(delta);
    }
}
