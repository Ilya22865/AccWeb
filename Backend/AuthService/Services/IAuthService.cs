using AuthService.DTO.Auth;

namespace AuthService.Services;

public interface IAuthService
{
    Task<LoginResponse> LoginWithSteamAsync(SteamProfile profile);
    Task<RefreshTokenResponse> RefreshAsync(RefreshTokenRequest request);
}
