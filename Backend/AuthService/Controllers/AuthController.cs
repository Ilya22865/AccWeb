using AuthService.DTO.Auth;
using AuthService.Services;
using Microsoft.AspNetCore.Mvc;

namespace AuthService.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class AuthController : ControllerBase
    {
        private readonly IAuthService _authService;
        private readonly ISteamAuthService _steamAuthService;

        public AuthController(IAuthService authService, ISteamAuthService steamAuthService)
        {
            _authService = authService;
            _steamAuthService = steamAuthService;
        }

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

        [HttpGet("steam/login")]
        public IActionResult SteamLogin()
        {
            return Redirect(_steamAuthService.BuildLoginUrl());
        }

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
