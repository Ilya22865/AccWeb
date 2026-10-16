using AuthService.DTO.Auth;

namespace AuthService.Services;

// Контракт сервиса аутентификации.
public interface IAuthService
{
    // Вход/регистрация пользователя через Steam.
    Task<LoginResponse> LoginWithSteamAsync(SteamProfile profile);
    // Обновление access-токена по refresh-токену.
    Task<RefreshTokenResponse> RefreshAsync(RefreshTokenRequest request);
}
