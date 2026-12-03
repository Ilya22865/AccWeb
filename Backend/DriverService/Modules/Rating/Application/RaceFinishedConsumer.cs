using DriverService.Modules.Drivers.Domain;
using DriverService.Modules.Drivers.Infrastructure;
using DriverService.Modules.Notifications;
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

        // Событие могут доставить повторно (at-least-once): гонку считаем только один раз.
        if (await db.RatingHistories.AnyAsync(h => h.RaceId == @event.RaceId, ct))
        {
            Logger.LogInformation("Гонка {RaceId} уже учтена в рейтинге — пропускаю", @event.RaceId);
            return;
        }

        var participants = await ValidateAgainstEntriesAsync(db, @event, ct);

        var ids = participants.Select(p => p.AuthUserId).Distinct().ToList();
        var drivers = await db
            .Drivers.Where(d => ids.Contains(d.AuthUserId))
            .ToDictionaryAsync(d => d.AuthUserId, ct);

        // race.finished может прийти раньше user.registered. Создаём заглушку,
        // чтобы рейтинг за гонку не потерялся; UserRegisteredConsumer потом
        // дозаполнит SteamId/ник/аватар, не трогая рейтинг.
        foreach (var authUserId in ids.Where(id => !drivers.ContainsKey(id)))
        {
            var stub = Driver.Create(
                authUserId,
                $"pending:{authUserId}",
                $"Driver #{authUserId}",
                null
            );
            db.Drivers.Add(stub);
            drivers[authUserId] = stub;
            Logger.LogWarning(
                "Профиль AuthUserId={AuthUserId} ещё не создан — создана заглушка для гонки {RaceId}",
                authUserId,
                @event.RaceId
            );
        }

        // Рейтинги берём из собственной БД и фиксируем до начала пересчёта,
        // чтобы изменение одного пилота не влияло на расчёт остальных.
        var ratingsBefore = drivers.ToDictionary(kv => kv.Key, kv => kv.Value.Rating);

        foreach (var participant in participants)
        {
            var driver = drivers[participant.AuthUserId];

            // Пилот без профиля считается соперником с рейтингом по умолчанию,
            // иначе места впереди него искажали бы расчёт.
            var rivalRatings = participants
                .Where(p => p.AuthUserId != participant.AuthUserId)
                .Select(p =>
                    ratingsBefore.TryGetValue(p.AuthUserId, out var r) ? r : Driver.DefaultRating
                )
                .ToArray();

            var myRating = ratingsBefore[participant.AuthUserId];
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

            db.Notifications.Add(Notification.Create(
                driver.Id,
                NotificationType.RaceFinished,
                "Гонка завершена",
                $"Вы финишировали на месте {participant.Position}. Рейтинг: {myRating} → {driver.Rating} ({delta:+#;-#;0})",
                teamId: participant.TeamId,
                raceId: @event.RaceId
            ));
        }

        await UpdateTeamStatsAsync(db, participants, ct);

        await db.SaveChangesAsync(ct);
    }

    /// <summary>
    /// Обновляет счётчик гонок и средний рейтинг команд, участвовавших в заезде.
    /// Средний рейтинг считается по активному составу уже после пересчёта Elo.
    /// </summary>
    private static async Task UpdateTeamStatsAsync(
        AppDbContext db,
        IReadOnlyCollection<Participant> participants,
        CancellationToken ct
    )
    {
        var teamIds = participants
            .Where(p => p.TeamId > 0)
            .Select(p => p.TeamId)
            .Distinct()
            .ToList();

        if (teamIds.Count == 0)
            return;

        var teams = await db
            .Teams.Where(t => teamIds.Contains(t.Id))
            .Include(t => t.Members)
            .ThenInclude(m => m.Driver)
            .ToListAsync(ct);

        foreach (var team in teams)
        {
            var activeRatings = team
                .Members.Where(m => m.LeftAt is null)
                .Select(m => m.Driver.Rating)
                .ToArray();

            team.RacesCount++;
            if (activeRatings.Length > 0)
                team.AverageRating = activeRatings.Average();
        }
    }

    /// <summary>
    /// Результаты должны соответствовать заявкам на гонку. Если заявок нет,
    /// гонка считается ручной/легаси и результаты принимаются как есть.
    /// Несоответствие — ошибка контракта: событие уходит в DLQ, а не начисляет
    /// рейтинг произвольным пользователям.
    /// </summary>
    private async Task<List<Participant>> ValidateAgainstEntriesAsync(
        AppDbContext db,
        RaceFinishedEvent @event,
        CancellationToken ct
    )
    {
        var raceId = @event.RaceId;
        var duplicate = @event
            .Participants.GroupBy(p => p.AuthUserId)
            .FirstOrDefault(g => g.Count() > 1);
        if (duplicate is not null)
            throw new InvalidOperationException(
                $"Race {raceId} contains duplicate participant AuthUserId={duplicate.Key}"
            );

        var invalidPosition = @event.Participants.FirstOrDefault(p => p.Position < 1);
        if (invalidPosition is not null)
            throw new InvalidOperationException(
                $"Race {raceId} contains invalid position {invalidPosition.Position} for AuthUserId={invalidPosition.AuthUserId}"
            );

        var duplicatePosition = @event
            .Participants.GroupBy(p => p.Position)
            .FirstOrDefault(g => g.Count() > 1);
        if (duplicatePosition is not null)
            throw new InvalidOperationException(
                $"Race {raceId} contains duplicate position {duplicatePosition.Key}"
            );

        var entries = await db
            .TeamEntryDrivers.Where(d => d.RaceId == @event.RaceId)
            .Select(d => new { d.Driver.AuthUserId, d.TeamEntry.TeamId })
            .ToListAsync(ct);

        if (entries.Count == 0)
        {
            Logger.LogInformation(
                "У гонки {RaceId} нет заявок — результаты считаются ручными",
                @event.RaceId
            );
            return @event.Participants;
        }

        var allowed = entries
            .GroupBy(e => e.AuthUserId)
            .ToDictionary(g => g.Key, g => g.Select(x => x.TeamId).ToHashSet());

        var invalid = @event
            .Participants.Where(p =>
                !allowed.TryGetValue(p.AuthUserId, out var teams)
                || (p.TeamId > 0 && !teams.Contains(p.TeamId))
            )
            .ToList();

        if (invalid.Count > 0)
        {
            Logger.LogError(
                "Гонка {RaceId}: результаты содержат пилотов вне заявок: {Participants}",
                @event.RaceId,
                string.Join(", ", invalid.Select(p => $"{p.AuthUserId}/team {p.TeamId}"))
            );
            throw new InvalidOperationException(
                $"Race results for race {raceId} contain participants without a matching entry"
            );
        }

        return @event.Participants;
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
