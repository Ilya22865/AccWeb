namespace AuthService.Services;

// Контракт входа через Steam OpenID.
public interface ISteamAuthService
{
    /// <summary>Строит URL, на который надо отправить браузер для входа через Steam.</summary>
    string BuildLoginUrl();

    /// <summary>
    /// Проверяет ответ Steam OpenID и, если он валиден, возвращает профиль игрока.
    /// Возвращает null, если проверка не прошла.
    /// </summary>
    Task<SteamProfile?> ValidateCallbackAsync(IQueryCollection query);
}

/// <summary>Минимальные данные игрока, которые Steam отдаёт при входе.</summary>
public record SteamProfile(string SteamId, string NickName, string? AvatarUrl);
