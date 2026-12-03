using AuthService.DTO.Auth;

namespace AuthService.Services;

// Контракт сервиса аутентификации.
public interface IAuthService
{
    // Вход/регистрация через Steam: создаёт/обновляет пользователя и возвращает одноразовый код.
    Task<string> CreateSteamLoginCodeAsync(SteamProfile profile);
    // Меняет одноразовый код на access/refresh токены (начало сессии).
    Task<LoginResponse> ExchangeCodeAsync(string code);
    // Обновление пары токенов по refresh-токену (ротация + защита от повторного использования).
    Task<RefreshTokenResponse> RefreshAsync(RefreshTokenRequest request);
    // Завершает текущую сессию. Идемпотентно: неизвестный токен не считается ошибкой.
    Task LogoutAsync(string refreshToken);
    // Завершает все сессии пользователя.
    Task LogoutAllAsync(int userId);
}
