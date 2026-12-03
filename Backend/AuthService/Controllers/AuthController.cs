using AuthService.DTO.Auth;
using AuthService.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Shared.Auth;

namespace AuthService.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [EnableRateLimiting("auth")]
    // REST-контроллер аутентификации: вход через Steam, сессии и выход.
    public class AuthController : ControllerBase
    {
        private const string SteamStateCookie = "accweb_steam_state";
        private static readonly TimeSpan SteamStateLifetime = TimeSpan.FromMinutes(10);

        private readonly IAuthService _authService;
        private readonly ISteamAuthService _steamAuthService;
        private readonly IConfiguration _configuration;
        private readonly ILogger<AuthController> _logger;

        public AuthController(
            IAuthService authService,
            ISteamAuthService steamAuthService,
            IConfiguration configuration,
            ILogger<AuthController> logger
        )
        {
            _authService = authService;
            _steamAuthService = steamAuthService;
            _configuration = configuration;
            _logger = logger;
        }

        // Обновляет пару access/refresh токенов по действующему refresh-токену.
        [HttpPost("refresh")]
        public async Task<IActionResult> Refresh([FromBody] RefreshTokenRequest request) =>
            Ok(await _authService.RefreshAsync(request));

        [HttpGet("steam/login")]
        public IActionResult SteamLogin()
        {
            // Одноразовый state храним в HttpOnly-cookie и проверяем на callback.
            var state = TokenSecrets.Generate(32);
            Response.Cookies.Append(
                SteamStateCookie,
                state,
                new CookieOptions
                {
                    HttpOnly = true,
                    Secure = Request.IsHttps,
                    SameSite = SameSiteMode.Lax,
                    MaxAge = SteamStateLifetime,
                    Path = "/api/auth",
                    IsEssential = true,
                }
            );

            return Redirect(_steamAuthService.BuildLoginUrl(state));
        }

        // Steam возвращает пользователя сюда. Токены в URL не кладём: редиректим на фронтенд
        // с одноразовым кодом во фрагменте (#code=...), фрагмент не уходит на сервер и в Referer.
        [HttpGet("steam/callback")]
        public async Task<IActionResult> SteamCallback()
        {
            var callbackUrl =
                _configuration["Frontend:CallbackUrl"]
                ?? throw new InvalidOperationException(
                    "Frontend:CallbackUrl не задан. Проверь FRONTEND_CALLBACK_URL в .env."
                );

            var expectedState = Request.Cookies[SteamStateCookie];
            Response.Cookies.Delete(
                SteamStateCookie,
                new CookieOptions
                {
                    Secure = Request.IsHttps,
                    SameSite = SameSiteMode.Lax,
                    Path = "/api/auth",
                }
            );

            var profile = await _steamAuthService.ValidateCallbackAsync(
                Request.Query,
                expectedState
            );
            if (profile is null)
                return Redirect($"{callbackUrl}#error=steam_validation_failed");

            try
            {
                var code = await _authService.CreateSteamLoginCodeAsync(profile);
                return Redirect($"{callbackUrl}#code={Uri.EscapeDataString(code)}");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Не удалось завершить вход через Steam");
                return Redirect($"{callbackUrl}#error=login_failed");
            }
        }

        // Меняет одноразовый код на токены.
        [HttpPost("steam/exchange")]
        public async Task<IActionResult> Exchange([FromBody] ExchangeCodeRequest request) =>
            Ok(await _authService.ExchangeCodeAsync(request.Code));

        // Выход из текущей сессии (по refresh-токену; access-токен живёт ещё до 2 минут).
        [HttpPost("logout")]
        public async Task<IActionResult> Logout([FromBody] LogoutRequest request)
        {
            await _authService.LogoutAsync(request.RefreshToken);
            return NoContent();
        }

        // Выход со всех устройств.
        [Authorize]
        [HttpPost("logout-all")]
        public async Task<IActionResult> LogoutAll()
        {
            var userId = User.GetUserId() ?? throw new UnauthorizedAccessException("User ID is missing");
            await _authService.LogoutAllAsync(userId);
            return NoContent();
        }
    }
}
