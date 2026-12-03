using RaceDirectorService.Contracts;
using RaceDirectorService.Domain;

namespace RaceDirectorService.Application;

public interface IRaceService
{
    Task<PagedResponse<RaceResponse>> GetAllAsync(
        int page = 1,
        int pageSize = 20,
        bool includeCancelled = false,
        RaceStatus? status = null,
        CancellationToken ct = default
    );

    Task<RaceResponse?> GetByIdAsync(int raceId, CancellationToken ct = default);

    /// <summary>Статусы нескольких гонок одним запросом (вместо N+1 из DriverService).</summary>
    Task<IReadOnlyDictionary<int, string>> GetStatusesAsync(
        IReadOnlyCollection<int> raceIds,
        CancellationToken ct = default
    );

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

    Task<RaceResponse> CloseRegistrationAsync(int raceId, int authUserId, bool isAdmin, CancellationToken ct = default);
    Task<RaceResponse> OpenRegistrationAsync(int raceId, int authUserId, bool isAdmin, CancellationToken ct = default);
    Task<RaceResponse> StartAsync(int raceId, int authUserId, bool isAdmin, CancellationToken ct = default);
    Task<RaceResponse> CancelAsync(int raceId, int authUserId, bool isAdmin, CancellationToken ct = default);

    Task<RaceResponse> FinishAsync(
        int raceId,
        int authUserId,
        bool isAdmin,
        FinishRaceRequest request,
        CancellationToken ct = default
    );

    Task<IReadOnlyList<RaceResultResponse>> GetResultsAsync(int raceId, CancellationToken ct = default);
}
