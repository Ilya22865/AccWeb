using Microsoft.EntityFrameworkCore;
using RaceDirectorService.Contracts;
using RaceDirectorService.Data;
using RaceDirectorService.Domain;
using Shared.Domain;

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
        CancellationToken ct = default
    )
    {
        page = page < 1 ? 1 : page;
        pageSize = pageSize < 1 ? 20 : (pageSize > 100 ? 100 : pageSize);

        var query = _context.Races.AsNoTracking();
        if (!includeCancelled)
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
            request.Status,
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

        race.EnsureCanEdit(authUserId, isAdmin);
        _context.Races.Remove(race);
        await _context.SaveChangesAsync(ct);
    }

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
