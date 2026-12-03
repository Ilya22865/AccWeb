namespace AuthService.Services;

// Контракт входа через Steam OpenID.
public interface ISteamAuthService
{
    /// <summary>
    /// Строит URL, на который надо отправить браузер для входа через Steam.
    /// state — одноразовое значение для защиты от login CSRF.
    /// </summary>
    string BuildLoginUrl(string state);

    /// <summary>
    /// Проверяет state и ответ Steam OpenID; возвращает профиль игрока или null.
    /// </summary>
    Task<SteamProfile?> ValidateCallbackAsync(IQueryCollection query, string? expectedState);
}

/// <summary>Минимальные данные игрока, которые Steam отдаёт при входе.</summary>
public record SteamProfile(string SteamId, string NickName, string? AvatarUrl);
