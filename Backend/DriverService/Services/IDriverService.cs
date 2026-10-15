using DriverService.DTO;

namespace DriverService.Services;

public interface IDriverService
{
    Task<ProfileResponse?> GetMeAsync(int authUserId, CancellationToken ct = default);
    Task<ProfileResponse?> GetByIdAsync(int id, CancellationToken ct = default);
    Task<ProfileResponse?> UpdateMeAsync(
        int authUserId,
        UpdateProfileRequest request,
        CancellationToken ct = default
    );
}
