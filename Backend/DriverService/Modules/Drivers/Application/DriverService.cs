using DriverService.Modules.Drivers.Contracts;
using DriverService.Modules.Drivers.Domain;
using DriverService.Modules.Drivers.Infrastructure;
using DriverService.Shared.Contracts;
using Microsoft.EntityFrameworkCore;

namespace DriverService.Modules.Drivers.Application;

public class DriverService : IDriverService
{
    private readonly AppDbContext _context;

    public DriverService(AppDbContext context)
    {
        _context = context;
    }

    private static ProfileResponse MapProfile(Driver driver) =>
        new(
            Id: driver.Id,
            FullName: driver.FullName,
            NickName: driver.NickName,
            Country: driver.Country?.ToUpperInvariant(),
            AvatarUrl: driver.AvatarUrl,
            Rating: driver.Rating,
            Rank: driver.Rank,
            RacesCount: driver.RacesCount,
            WinsCount: driver.WinsCount,
            TopTenCount: driver.TopTenCount,
            PodiumsCount: driver.PodiumsCount
        );

    public async Task<ProfileResponse?> GetMeAsync(int authUserId, CancellationToken ct = default)
    {
        var driver = await _context.Drivers.FirstOrDefaultAsync(
            d => d.AuthUserId == authUserId,
            ct
        );
        return driver is null ? null : MapProfile(driver);
    }

    public async Task<ProfileResponse?> GetByIdAsync(int id, CancellationToken ct = default)
    {
        var driver = await _context.Drivers.FindAsync([id], CancellationToken.None);
        return driver is null ? null : MapProfile(driver);
    }

    public async Task<PagedResponse<ProfileResponse>> GetAllAsync(
        int page = 1,
        int pageSize = 20,
        string? search = null,
        CancellationToken ct = default
    )
    {
        page = page < 1 ? 1 : page;
        pageSize = pageSize < 1 ? 20 : (pageSize > 100 ? 100 : pageSize);

        var query = _context.Drivers.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            var pattern = $"%{term}%";
            query = query.Where(d =>
                EF.Functions.ILike(d.NickName, pattern)
                || (d.FullName != null && EF.Functions.ILike(d.FullName, pattern))
            );
        }

        var totalCount = await query.CountAsync(ct);
        var drivers = await query
            .OrderByDescending(d => d.Rating)
            .ThenBy(d => d.NickName)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(ct);
        var items = drivers.Select(MapProfile).ToList();

        var totalPages = (int)Math.Ceiling(totalCount / (double)pageSize);
        return new PagedResponse<ProfileResponse>(items, page, pageSize, totalCount, totalPages);
    }

    public async Task<ProfileResponse?> UpdateMeAsync(
        int authUserId,
        UpdateProfileRequest request,
        CancellationToken ct = default
    )
    {
        var driver = await _context.Drivers.FirstOrDefaultAsync(
            d => d.AuthUserId == authUserId,
            ct
        );
        if (driver is null)
            return null;
        driver.FullName = request.FullName.Trim();
        driver.Country = string.IsNullOrWhiteSpace(request.Country)
            ? null
            : request.Country.ToUpperInvariant();
        await _context.SaveChangesAsync(ct);
        return MapProfile(driver);
    }

    public async Task<RatingResponse?> GetRatingAsync(int driverId, CancellationToken ct = default)
    {
        var driver = await _context.Drivers.FirstOrDefaultAsync(d => d.Id == driverId, ct);
        if (driver is null)
            return null;
        return new RatingResponse(
            Rating: driver.Rating,
            Rank: driver.Rank,
            RacesCount: driver.RacesCount,
            WinsCount: driver.WinsCount,
            PodiumsCount: driver.PodiumsCount,
            TopTenCount: driver.TopTenCount
        );
    }

    public async Task<PagedResponse<RatingHistoryResponse>?> GetRatingHistoryAsync(
        int driverId,
        int page = 1,
        int pageSize = 20,
        CancellationToken ct = default
    )
    {
        var driverExists = await _context.Drivers.AnyAsync(d => d.Id == driverId, ct);
        if (!driverExists)
            return null;
        if (page < 1)
            page = 1;
        if (pageSize < 1)
            pageSize = 20;
        if (pageSize > 100)
            pageSize = 100;

        var totalCount = await _context
            .RatingHistories.Where(h => h.DriverId == driverId)
            .CountAsync(ct);
        var items = await _context
            .RatingHistories.Where(h => h.DriverId == driverId)
            .OrderByDescending(h => h.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(h => new RatingHistoryResponse(
                Id: h.Id,
                RaceId: h.RaceId,
                Position: h.Position,
                OldRating: h.OldRating,
                NewRating: h.NewRating,
                RatingDelta: h.RatingDelta,
                CreatedAt: h.CreatedAt
            ))
            .ToListAsync(ct);

        var totalPages = (int)Math.Ceiling(totalCount / (double)pageSize);
        return new PagedResponse<RatingHistoryResponse>(
            items,
            page,
            pageSize,
            totalCount,
            totalPages
        );
    }
}
