using DriverService.Modules.Drivers.Contracts;
using DriverService.Shared.Contracts;

namespace DriverService.Modules.Drivers.Application;

public interface IDriverService
{
    Task<ProfileResponse?> GetMeAsync(int authUserId, CancellationToken ct = default);
    Task<ProfileResponse?> GetByIdAsync(int id, CancellationToken ct = default);
    Task<PagedResponse<ProfileResponse>> GetAllAsync(
        int page = 1,
        int pageSize = 20,
        string? search = null,
        CancellationToken ct = default
    );
    Task<ProfileResponse?> UpdateMeAsync(
        int authUserId,
        UpdateProfileRequest request,
        CancellationToken ct = default
    );
    Task<RatingResponse?> GetRatingAsync(int driverId, CancellationToken ct = default);
    Task<PagedResponse<RatingHistoryResponse>?> GetRatingHistoryAsync(
        int driverId,
        int page = 1,
        int pageSize = 20,
        CancellationToken ct = default
    );
}
