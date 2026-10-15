using DriverService.DTO;
using DriverService.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shared.Auth;

namespace DriverService.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class DriverController : ControllerBase
    {
        private readonly IDriverService _driverService;

        public DriverController(IDriverService driverService)
        {
            _driverService = driverService;
        }

        [Authorize]
        [HttpGet("getMe")]
        public async Task<IActionResult> GetMe()
        {
            if (User.GetUserId() is not int authUserId)
                return Unauthorized();
            var dto = await _driverService.GetMeAsync(authUserId);
            if (dto is null)
                return NotFound(new { message = "Пилот не найден" });
            return Ok(dto);
        }

        [HttpGet("{id}")]
        public async Task<IActionResult> GetById(int id)
        {
            var dto = await _driverService.GetByIdAsync(id);
            if (dto is null)
                return NotFound(new { message = "Пилот не найден" });
            return Ok(dto);
        }

        [Authorize]
        [HttpPut("updateMe")]
        public async Task<IActionResult> UpdateMe([FromBody] UpdateProfileRequest request)
        {
            if (User.GetUserId() is not int authUserId)
                return Unauthorized();
            var dto = await _driverService.UpdateMeAsync(authUserId, request);
            if (dto is null)
                return NotFound(new { message = "Пилот не найден" });
            return Ok(dto);
        }
    }
}
