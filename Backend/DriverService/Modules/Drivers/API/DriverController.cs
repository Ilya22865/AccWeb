using DriverService.Modules.Drivers.Application;
using DriverService.Modules.Drivers.Contracts;
using DriverService.Shared.Contracts;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shared.Auth;
using Shared.Domain;

namespace DriverService.Modules.Drivers.Api;

[ApiController]
[Route("api/[controller]")]
public class DriversController : ControllerBase
{
    private readonly IDriverService _driverService;

    public DriversController(IDriverService driverService)
    {
        _driverService = driverService;
    }

    [Authorize]
    [HttpGet("me")]
    public async Task<ActionResult<ProfileResponse>> GetMe()
    {
        if (User.GetUserId() is not int authUserId)
            return Unauthorized();
        var dto = await _driverService.GetMeAsync(authUserId);
        return dto is null ? throw new NotFoundException("Пилот не найден") : Ok(dto);
    }

    [HttpGet]
    public async Task<ActionResult<PagedResponse<ProfileResponse>>> GetAll(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        [FromQuery] string? search = null,
        CancellationToken ct = default
    )
    {
        var drivers = await _driverService.GetAllAsync(page, pageSize, search, ct);
        return Ok(drivers);
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<ProfileResponse>> GetById(int id)
    {
        var dto = await _driverService.GetByIdAsync(id);
        return dto is null ? throw new NotFoundException("Пилот не найден") : Ok(dto);
    }

    [Authorize]
    [HttpPut("me")]
    [HttpPut("updateMe")]
    public async Task<ActionResult<ProfileResponse>> UpdateMe(
        [FromBody] UpdateProfileRequest request
    )
    {
        if (User.GetUserId() is not int authUserId)
            return Unauthorized();
        var dto = await _driverService.UpdateMeAsync(authUserId, request);
        return dto is null ? throw new NotFoundException("Пилот не найден") : Ok(dto);
    }

    [HttpGet("{driverId:int}/ratingHistory")]
    public async Task<ActionResult<PagedResponse<RatingHistoryResponse>>> GetRatingHistory(
        [FromRoute] int driverId,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken ct = default
    )
    {
        var ratingHistoryResponse = await _driverService.GetRatingHistoryAsync(
            driverId,
            page,
            pageSize,
            ct
        );
        return ratingHistoryResponse is null
            ? throw new NotFoundException("Driver not found")
            : Ok(ratingHistoryResponse);
    }

    [HttpGet("{driverId:int}/driverRating")]
    public async Task<ActionResult<RatingResponse>> GetDriverRating(
        [FromRoute] int driverId,
        CancellationToken ct = default
    )
    {
        var rating = await _driverService.GetRatingAsync(driverId, ct);
        return rating is null ? throw new NotFoundException("Driver not found") : Ok(rating);
    }
}
