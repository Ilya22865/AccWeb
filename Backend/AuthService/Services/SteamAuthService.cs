using System.Security.Cryptography;
using System.Xml.Linq;

namespace AuthService.Services;

/// <summary>
/// Вход через Steam. Steam использует OpenID 2.0 (не OAuth):
///   1) отправляем браузер на steamcommunity.com/openid/login;
///   2) Steam возвращает пользователя с набором openid.* параметров;
///   3) мы отправляем эти параметры обратно с mode=check_authentication и проверяем is_valid:true;
///   4) вытаскиваем SteamID64 из openid.claimed_id и берём ник/аватар из профиля.
/// </summary>
public class SteamAuthService : ISteamAuthService
{
    private const string OpenIdEndpoint = "https://steamcommunity.com/openid/login";
    private const string OpenIdNs = "http://specs.openid.net/auth/2.0";
    private const string IdentifierSelect = "http://specs.openid.net/auth/2.0/identifier_select";
    private const string ClaimedIdPrefix = "https://steamcommunity.com/openid/id/";

    private readonly HttpClient _http;
    private readonly IConfiguration _configuration;
    private readonly ILogger<SteamAuthService> _logger;

    public SteamAuthService(
        HttpClient http,
        IConfiguration configuration,
        ILogger<SteamAuthService> logger
    )
    {
        _http = http;
        _configuration = configuration;
        _logger = logger;
    }

    // Формирует URL редиректа на страницу входа Steam.
    public string BuildLoginUrl(string state)
    {
        var realm =
            _configuration["Steam:Realm"]
            ?? throw new InvalidOperationException(
                "Steam:Realm не задан. Проверь STEAM_REALM в .env."
            );
        var returnTo =
            _configuration["Steam:ReturnUrl"]
            ?? throw new InvalidOperationException(
                "Steam:ReturnUrl не задан. Проверь STEAM_RETURN_URL в .env."
            );

        // Steam возвращает return_to без изменений, поэтому state доедет до callback.
        var separator = returnTo.Contains('?') ? '&' : '?';
        var returnToWithState =
            $"{returnTo}{separator}state={Uri.EscapeDataString(state)}";

        var parameters = new Dictionary<string, string>
        {
            ["openid.ns"] = OpenIdNs,
            ["openid.mode"] = "checkid_setup",
            ["openid.return_to"] = returnToWithState,
            ["openid.realm"] = realm,
            ["openid.identity"] = IdentifierSelect,
            ["openid.claimed_id"] = IdentifierSelect,
        };

        var query = string.Join(
            "&",
            parameters.Select(p =>
                $"{Uri.EscapeDataString(p.Key)}={Uri.EscapeDataString(p.Value)}"
            )
        );

        return $"{OpenIdEndpoint}?{query}";
    }

    // Проверяет ответ Steam OpenID и возвращает профиль игрока либо null при неудаче.
    public async Task<SteamProfile?> ValidateCallbackAsync(
        IQueryCollection query,
        string? expectedState
    )
    {
        // Login CSRF: state из URL должен совпасть с HttpOnly-cookie, которую мы выставили.
        var state = query["state"].ToString();
        if (
            string.IsNullOrEmpty(expectedState)
            || !CryptographicOperations.FixedTimeEquals(
                System.Text.Encoding.UTF8.GetBytes(state),
                System.Text.Encoding.UTF8.GetBytes(expectedState)
            )
        )
        {
            _logger.LogWarning("Steam callback: state отсутствует или не совпадает");
            return null;
        }

        // Собираем все openid.* параметры, которые вернул Steam.
        var form = new Dictionary<string, string>();
        foreach (var (key, value) in query)
        {
            if (key.StartsWith("openid.", StringComparison.OrdinalIgnoreCase))
                form[key] = value.ToString();
        }

        if (form.Count == 0)
            return null;

        // Отправляем их обратно на проверку.
        form["openid.mode"] = "check_authentication";

        using var content = new FormUrlEncodedContent(form);
        using var response = await _http.PostAsync(OpenIdEndpoint, content);
        var body = await response.Content.ReadAsStringAsync();

        if (!response.IsSuccessStatusCode || !body.Contains("is_valid:true", StringComparison.Ordinal))
        {
            _logger.LogWarning("Steam OpenID не подтвердил вход. Ответ: {Body}", body);
            return null;
        }

        var claimedIdKey = query.Keys.FirstOrDefault(k =>
            k.Equals("openid.claimed_id", StringComparison.OrdinalIgnoreCase)
        );
        if (claimedIdKey is null)
            return null;

        var claimedId = query[claimedIdKey].ToString();
        if (!claimedId.StartsWith(ClaimedIdPrefix, StringComparison.Ordinal))
            return null;

        var steamId = claimedId[ClaimedIdPrefix.Length..];
        return await GetProfileAsync(steamId);
    }

    // Получает ник и аватар из публичного XML-профиля Steam.
    private async Task<SteamProfile?> GetProfileAsync(string steamId)
    {
        try
        {
            // Публичный XML профиля — без Steam Web API key.
            var xml = await _http.GetStringAsync(
                $"https://steamcommunity.com/profiles/{steamId}?xml=1"
            );

            var root = XDocument.Parse(xml).Root;
            var nickName = root?.Element("steamID")?.Value?.Trim();
            var avatarUrl = root?.Element("avatarFull")?.Value?.Trim();

            if (string.IsNullOrWhiteSpace(nickName))
                return null;

            return new SteamProfile(
                steamId,
                nickName,
                string.IsNullOrWhiteSpace(avatarUrl) ? null : avatarUrl
            );
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Не удалось получить профиль Steam для {SteamId}", steamId);
            return null;
        }
    }
}
