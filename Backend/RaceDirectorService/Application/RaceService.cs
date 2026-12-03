using Microsoft.EntityFrameworkCore;
using RaceDirectorService.Contracts;
using RaceDirectorService.Data;
using RaceDirectorService.Domain;
using System.Text.Json;
using Shared.Domain;
using Shared.Events;
using Shared.Kafka;

namespace RaceDirectorService.Application;

public class RaceService : IRaceService
{
    private readonly AppDbContext _context;

    public RaceService(AppDbContext context)
    {
        _context = context;
    }

    public async Task<PagedResponse<RaceResponse>> GetAllAsync(
        int page = 1,
        int pageSize = 20,
        bool includeCancelled = false,
        RaceStatus? status = null,
        CancellationToken ct = default
    )
    {
        page = page < 1 ? 1 : page;
        pageSize = pageSize < 1 ? 20 : (pageSize > 100 ? 100 : pageSize);

        var query = _context.Races.AsNoTracking();
        if (status is not null)
            query = query.Where(r => r.Status == status);
        else if (!includeCancelled)
            query = query.Where(r => r.Status != RaceStatus.Cancelled);

        var totalCount = await query.CountAsync(ct);
        var items = await query
            .OrderBy(r => r.StartsAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(r => new RaceResponse(
                r.Id,
                r.Name,
                r.Track,
                r.StartsAt,
                r.Laps,
                r.Description,
                r.Status,
                r.CreatedByAuthUserId,
                r.CreatedAt
            ))
            .ToListAsync(ct);

        var totalPages = (int)Math.Ceiling(totalCount / (double)pageSize);
        return new PagedResponse<RaceResponse>(items, page, pageSize, totalCount, totalPages);
    }

    public async Task<RaceResponse?> GetByIdAsync(int raceId, CancellationToken ct = default)
    {
        var race = await _context.Races.AsNoTracking().FirstOrDefaultAsync(r => r.Id == raceId, ct);
        return race is null ? null : ToResponse(race);
    }

    public async Task<IReadOnlyDictionary<int, string>> GetStatusesAsync(
        IReadOnlyCollection<int> raceIds,
        CancellationToken ct = default
    )
    {
        var ids = raceIds.Where(id => id > 0).Distinct().Take(200).ToArray();
        if (ids.Length == 0)
            return new Dictionary<int, string>();

        return await _context
            .Races.AsNoTracking()
            .Where(r => ids.Contains(r.Id))
            .ToDictionaryAsync(r => r.Id, r => r.Status.ToString(), ct);
    }

    public async Task<RaceResponse> CreateAsync(
        int authUserId,
        CreateRaceRequest request,
        CancellationToken ct = default
    )
    {
        if (request.StartsAt is null)
            throw new DomainException("Race start time is required");

        var race = Race.Create(
            request.Name,
            request.Track,
            request.StartsAt.Value,
            request.Laps,
            request.Description,
            authUserId
        );

        _context.Races.Add(race);
        await _context.SaveChangesAsync(ct);

        return ToResponse(race);
    }

    public async Task<RaceResponse> UpdateAsync(
        int raceId,
        int authUserId,
        bool isAdmin,
        UpdateRaceRequest request,
        CancellationToken ct = default
    )
    {
        var race = await _context.Races.FirstOrDefaultAsync(r => r.Id == raceId, ct);
        if (race is null)
            throw new NotFoundException("Race not found");

        race.Update(
            request.Name,
            request.Track,
            request.StartsAt,
            request.Laps,
            request.Description,
            authUserId,
            isAdmin
        );

        await _context.SaveChangesAsync(ct);
        return ToResponse(race);
    }

    public async Task DeleteAsync(
        int raceId,
        int authUserId,
        bool isAdmin,
        CancellationToken ct = default
    )
    {
        var race = await _context.Races.FirstOrDefaultAsync(r => r.Id == raceId, ct);
        if (race is null)
            throw new NotFoundException("Race not found");

        race.EnsureCanDelete(authUserId, isAdmin);
        _context.Races.Remove(race);
        await _context.SaveChangesAsync(ct);
    }

    public Task<RaceResponse> CloseRegistrationAsync(int raceId, int authUserId, bool isAdmin, CancellationToken ct = default) =>
        TransitionAsync(raceId, r => r.CloseRegistration(authUserId, isAdmin), ct);

    public Task<RaceResponse> OpenRegistrationAsync(int raceId, int authUserId, bool isAdmin, CancellationToken ct = default) =>
        TransitionAsync(raceId, r => r.OpenRegistration(authUserId, isAdmin), ct);

    public Task<RaceResponse> StartAsync(int raceId, int authUserId, bool isAdmin, CancellationToken ct = default) =>
        TransitionAsync(raceId, r => r.Start(authUserId, isAdmin), ct);

    public Task<RaceResponse> CancelAsync(int raceId, int authUserId, bool isAdmin, CancellationToken ct = default) =>
        TransitionAsync(
            raceId,
            r =>
            {
                r.Cancel(authUserId, isAdmin);
                AddToOutbox(KafkaTopics.RaceCancelled, new RaceCancelledEvent(r.Id));
            },
            ct
        );

    public Task<RaceResponse> FinishAsync(
        int raceId,
        int authUserId,
        bool isAdmin,
        FinishRaceRequest request,
        CancellationToken ct = default
    ) =>
        TransitionAsync(
            raceId,
            r =>
            {
                var results = request
                    .Results.Select(x =>
                        RaceResult.Create(x.AuthUserId, x.TeamId, x.Position, x.BestLapMs)
                    )
                    .ToList();

                r.Finish(results, authUserId, isAdmin);

                var participants = results
                    .OrderBy(x => x.Position)
                    .Select(x => new Participant(x.AuthUserId, x.Position, x.TeamId))
                    .ToList();
                AddToOutbox(KafkaTopics.RaceFinished, new RaceFinishedEvent(r.Id, participants));
            },
            ct
        );

    public async Task<IReadOnlyList<RaceResultResponse>> GetResultsAsync(
        int raceId,
        CancellationToken ct = default
    )
    {
        if (!await _context.Races.AnyAsync(r => r.Id == raceId, ct))
            throw new NotFoundException("Race not found");

        return await _context
            .RaceResults.AsNoTracking()
            .Where(x => x.RaceId == raceId)
            .OrderBy(x => x.Position)
            .Select(x => new RaceResultResponse(x.AuthUserId, x.TeamId, x.Position, x.BestLapMs))
            .ToListAsync(ct);
    }

    // Меняет статус и пишет событие в outbox одним SaveChanges, т.е. в одной транзакции.
    private async Task<RaceResponse> TransitionAsync(
        int raceId,
        Action<Race> action,
        CancellationToken ct
    )
    {
        var race = await _context.Races.FirstOrDefaultAsync(r => r.Id == raceId, ct);
        if (race is null)
            throw new NotFoundException("Race not found");

        action(race);
        await _context.SaveChangesAsync(ct);
        return ToResponse(race);
    }

    private void AddToOutbox<T>(string topic, T @event) =>
        _context.OutboxMessages.Add(
            new OutboxMessage { Topic = topic, Payload = JsonSerializer.Serialize(@event) }
        );

    private static RaceResponse ToResponse(Race race) =>
        new(
            race.Id,
            race.Name,
            race.Track,
            race.StartsAt,
            race.Laps,
            race.Description,
            race.Status,
            race.CreatedByAuthUserId,
            race.CreatedAt
        );
}
