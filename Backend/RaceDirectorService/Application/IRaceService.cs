using RaceDirectorService.Contracts;

namespace RaceDirectorService.Application;

public interface IRaceService
{
    Task<PagedResponse<RaceResponse>> GetAllAsync(
        int page = 1,
        int pageSize = 20,
        bool includeCancelled = false,
        CancellationToken ct = default
    );

    Task<RaceResponse?> GetByIdAsync(int raceId, CancellationToken ct = default);

    Task<RaceResponse> CreateAsync(
        int authUserId,
        CreateRaceRequest request,
        CancellationToken ct = default
    );

    Task<RaceResponse> UpdateAsync(
        int raceId,
        int authUserId,
        bool isAdmin,
        UpdateRaceRequest request,
        CancellationToken ct = default
    );

    Task DeleteAsync(
        int raceId,
        int authUserId,
        bool isAdmin,
        CancellationToken ct = default
    );
}
