using AuthService.DTO.Auth;
using AuthService.Services;
using Microsoft.AspNetCore.Mvc;

namespace AuthService.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    // REST-контроллер аутентификации: обновление токена и вход через Steam.
    public class AuthController : ControllerBase
    {
        private readonly IAuthService _authService;
        private readonly ISteamAuthService _steamAuthService;

        // Внедряет сервис аутентификации и сервис входа через Steam.
        public AuthController(IAuthService authService, ISteamAuthService steamAuthService)
        {
            _authService = authService;
            _steamAuthService = steamAuthService;
        }

        // Обновляет пару access/refresh токенов по действующему refresh-токену.
        [HttpPost("refresh")]
        public async Task<IActionResult> Refresh([FromBody] RefreshTokenRequest request)
        {
            try
            {
                var result = await _authService.RefreshAsync(request);
                return Ok(result);
            }
            catch (Exception ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }

        // Перенаправляет пользователя на страницу входа Steam OpenID.
        [HttpGet("steam/login")]
        public IActionResult SteamLogin()
        {
            return Redirect(_steamAuthService.BuildLoginUrl());
        }

        // Обрабатывает ответ Steam OpenID и выполняет вход/регистрацию пользователя.
        [HttpGet("steam/callback")]
        public async Task<IActionResult> SteamCallback()
        {
            var profile = await _steamAuthService.ValidateCallbackAsync(Request.Query);
            if (profile is null)
                return BadRequest(new { message = "Steam OpenID validation failed" });

            try
            {
                var result = await _authService.LoginWithSteamAsync(profile);
                return Ok(result);
            }
            catch (Exception ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }
    }
}
