using DriverService.Modules.Drivers.Domain;
using DriverService.Modules.Drivers.Infrastructure;
using DriverService.Modules.Teams.Contracts;
using DriverService.Modules.Teams.Domain;
using Microsoft.EntityFrameworkCore;
using Shared.Domain;

namespace DriverService.Modules.Teams.Application;

/// <summary>
/// Заявки команды на гонку. На одну гонку команда может выставить две машины;
/// в каждой машине 1–5 активных участников команды.
/// </summary>
public class TeamEntryService : ITeamEntryService
{
    private readonly AppDbContext _context;

    public TeamEntryService(AppDbContext context)
    {
        _context = context;
    }

    private async Task<Driver> GetCurrentDriverAsync(int authUserId, CancellationToken ct)
    {
        var driver = await _context.Drivers.FirstOrDefaultAsync(
            d => d.AuthUserId == authUserId,
            ct
        );

        if (driver is null)
            throw new NotFoundException("Driver profile not found");

        return driver;
    }

    private async Task<Team> GetTeamOrThrowAsync(int teamId, CancellationToken ct)
    {
        var team = await _context
            .Teams.Include(t => t.Members)
            .FirstOrDefaultAsync(t => t.Id == teamId, ct);

        if (team is null)
            throw new NotFoundException("Team not found");

        return team;
    }

    private async Task<TeamEntry> GetEntryOrThrowAsync(
        int teamId,
        int entryId,
        CancellationToken ct
    )
    {
        var entry = await _context
            .TeamEntries.Include(e => e.Drivers)
            .FirstOrDefaultAsync(e => e.Id == entryId && e.TeamId == teamId, ct);

        if (entry is null)
            throw new NotFoundException("Entry not found");

        return entry;
    }

    private async Task EnsureTeamExistsAsync(int teamId, CancellationToken ct)
    {
        var exists = await _context.Teams.AnyAsync(t => t.Id == teamId, ct);
        if (!exists)
            throw new NotFoundException("Team not found");
    }

    private static int[] NormalizeDriverIds(IEnumerable<int> driverIds)
    {
        var raw = driverIds.ToArray();
        if (raw.Length is < TeamEntry.MinDrivers or > TeamEntry.MaxDrivers)
            throw new DomainException(
                $"A car must have between {TeamEntry.MinDrivers} and {TeamEntry.MaxDrivers} drivers"
            );
        if (raw.Any(id => id <= 0))
            throw new DomainException("Driver id must be positive");

        var ids = raw.Distinct().ToArray();
        if (raw.Length != ids.Length)
            throw new DomainException("Driver list contains duplicates");

        return ids;
    }

    private static void EnsureDriversAreActiveMembers(Team team, IReadOnlyCollection<int> driverIds)
    {
        var active = team
            .Members.Where(m => m.LeftAt is null)
            .Select(m => m.DriverId)
            .ToHashSet();

        var missing = driverIds.Where(id => !active.Contains(id)).ToArray();
        if (missing.Length > 0)
            throw new DomainException(
                $"Drivers are not active team members: {string.Join(", ", missing)}"
            );
    }

    private async Task EnsureDriversAreFreeInRaceAsync(
        int raceId,
        IReadOnlyCollection<int> driverIds,
        int? exceptEntryId,
        CancellationToken ct
    )
    {
        var query = _context.TeamEntryDrivers.Where(d =>
            d.RaceId == raceId && driverIds.Contains(d.DriverId)
        );

        if (exceptEntryId is not null)
            query = query.Where(d => d.TeamEntryId != exceptEntryId);

        var busy = await query.Select(d => d.DriverId).ToListAsync(ct);
        if (busy.Count > 0)
            throw new ConflictException(
                $"Drivers already assigned to another car in this race: {string.Join(", ", busy)}"
            );
    }

    private async Task<int> GetFreeSlotAsync(int teamId, int raceId, CancellationToken ct)
    {
        var used = await _context
            .TeamEntries.Where(e => e.TeamId == teamId && e.RaceId == raceId)
            .Select(e => e.Slot)
            .ToListAsync(ct);

        if (!used.Contains(1))
            return 1;
        if (!used.Contains(2))
            return 2;

        throw new ConflictException("Team already has 2 cars registered for this race");
    }

    private async Task<TeamEntryResponse> ReloadAsync(
        int teamId,
        int entryId,
        CancellationToken ct
    )
    {
        var entry = await _context
            .TeamEntries.AsNoTracking()
            .Include(e => e.Drivers)
            .ThenInclude(d => d.Driver)
            .FirstOrDefaultAsync(e => e.Id == entryId && e.TeamId == teamId, ct);

        if (entry is null)
            throw new NotFoundException("Entry not found");

        return entry.ToEntryResponse();
    }

    public async Task<IReadOnlyList<TeamEntryResponse>> GetEntriesAsync(
        int teamId,
        int? raceId,
        CancellationToken ct = default
    )
    {
        if (raceId is <= 0)
            throw new DomainException("Race id must be positive");

        await EnsureTeamExistsAsync(teamId, ct);

        var query = _context
            .TeamEntries.AsNoTracking()
            .Where(e => e.TeamId == teamId);

        if (raceId is not null)
            query = query.Where(e => e.RaceId == raceId);

        var entries = await query
            .Include(e => e.Drivers)
            .ThenInclude(d => d.Driver)
            .OrderBy(e => e.RaceId)
            .ThenBy(e => e.Slot)
            .ToListAsync(ct);

        return entries.Select(e => e.ToEntryResponse()).ToList();
    }

    public async Task<TeamEntryResponse?> GetEntryAsync(
        int teamId,
        int entryId,
        CancellationToken ct = default
    )
    {
        var entry = await _context
            .TeamEntries.AsNoTracking()
            .Include(e => e.Drivers)
            .ThenInclude(d => d.Driver)
            .FirstOrDefaultAsync(e => e.Id == entryId && e.TeamId == teamId, ct);

        return entry?.ToEntryResponse();
    }

    public async Task<TeamEntryResponse> CreateEntryAsync(
        int teamId,
        int authUserId,
        CreateTeamEntryRequest request,
        CancellationToken ct = default
    )
    {
        var actor = await GetCurrentDriverAsync(authUserId, ct);
        var team = await GetTeamOrThrowAsync(teamId, ct);
        team.EnsureOwner(actor.Id);

        var driverIds = NormalizeDriverIds(request.DriverIds);
        EnsureDriversAreActiveMembers(team, driverIds);
        await EnsureDriversAreFreeInRaceAsync(request.RaceId, driverIds, null, ct);

        var slot = request.Slot ?? await GetFreeSlotAsync(teamId, request.RaceId, ct);
        var slotTaken = await _context.TeamEntries.AnyAsync(
            e => e.TeamId == teamId && e.RaceId == request.RaceId && e.Slot == slot,
            ct
        );
        if (slotTaken)
            throw new ConflictException($"Car slot {slot} is already registered for this race");

        var entry = TeamEntry.Create(
            teamId,
            request.RaceId,
            slot,
            request.Name,
            request.CarNumber,
            driverIds
        );

        _context.TeamEntries.Add(entry);
        await _context.SaveChangesAsync(ct);

        return await ReloadAsync(teamId, entry.Id, ct);
    }

    public async Task<TeamEntryResponse> UpdateEntryAsync(
        int teamId,
        int entryId,
        int authUserId,
        UpdateTeamEntryRequest request,
        CancellationToken ct = default
    )
    {
        var actor = await GetCurrentDriverAsync(authUserId, ct);
        var team = await GetTeamOrThrowAsync(teamId, ct);
        team.EnsureOwner(actor.Id);

        var entry = await GetEntryOrThrowAsync(teamId, entryId, ct);

        if (request.Name is not null)
            entry.Rename(request.Name);
        if (request.CarNumber is not null)
            entry.ChangeCarNumber(request.CarNumber);

        if (request.DriverIds is not null)
        {
            var driverIds = NormalizeDriverIds(request.DriverIds);
            EnsureDriversAreActiveMembers(team, driverIds);
            await EnsureDriversAreFreeInRaceAsync(entry.RaceId, driverIds, entry.Id, ct);

            var current = entry.Drivers.ToDictionary(d => d.DriverId);
            var removed = current.Keys.Except(driverIds).Select(id => current[id]).ToList();
            _context.TeamEntryDrivers.RemoveRange(removed);

            entry.SetDrivers(driverIds);
        }

        await _context.SaveChangesAsync(ct);
        return await ReloadAsync(teamId, entry.Id, ct);
    }

    public async Task DeleteEntryAsync(
        int teamId,
        int entryId,
        int authUserId,
        CancellationToken ct = default
    )
    {
        var actor = await GetCurrentDriverAsync(authUserId, ct);
        var team = await GetTeamOrThrowAsync(teamId, ct);
        team.EnsureOwner(actor.Id);

        var entry = await GetEntryOrThrowAsync(teamId, entryId, ct);
        _context.TeamEntries.Remove(entry);
        await _context.SaveChangesAsync(ct);
    }
}
