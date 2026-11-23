using RaceDirectorService.Application;
using RaceDirectorService.Contracts;
using Shared.Auth;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace RaceDirectorService.Controllers;

[ApiController]
[Route("api/[controller]")]
public class RacesController : ControllerBase
{
    private readonly IRaceService _raceService;

    public RacesController(IRaceService raceService)
    {
        _raceService = raceService;
    }

    private int GetCurrentAuthUserId() =>
        User.GetUserId() ?? throw new UnauthorizedAccessException("User ID is missing");

    [HttpGet]
    public async Task<ActionResult<PagedResponse<RaceResponse>>> GetAll(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        [FromQuery] bool includeCancelled = false,
        CancellationToken ct = default
    )
    {
        var races = await _raceService.GetAllAsync(page, pageSize, includeCancelled, ct);
        return Ok(races);
    }

    [HttpGet("{raceId:int}")]
    public async Task<ActionResult<RaceResponse>> GetById(
        [FromRoute] int raceId,
        CancellationToken ct = default
    )
    {
        var race = await _raceService.GetByIdAsync(raceId, ct);
        return race is null ? NotFound(new { message = "Race not found" }) : Ok(race);
    }

    [Authorize]
    [HttpPost]
    public async Task<ActionResult<RaceResponse>> Create(
        [FromBody] CreateRaceRequest request,
        CancellationToken ct = default
    )
    {
        var race = await _raceService.CreateAsync(GetCurrentAuthUserId(), request, ct);
        return CreatedAtAction(nameof(GetById), new { raceId = race.Id }, race);
    }

    [Authorize]
    [HttpPut("{raceId:int}")]
    public async Task<ActionResult<RaceResponse>> Update(
        [FromRoute] int raceId,
        [FromBody] UpdateRaceRequest request,
        CancellationToken ct = default
    )
    {
        var race = await _raceService.UpdateAsync(
            raceId,
            GetCurrentAuthUserId(),
            User.IsInRole("Admin"),
            request,
            ct
        );
        return Ok(race);
    }

    [Authorize]
    [HttpDelete("{raceId:int}")]
    public async Task<IActionResult> Delete([FromRoute] int raceId, CancellationToken ct = default)
    {
        await _raceService.DeleteAsync(
            raceId,
            GetCurrentAuthUserId(),
            User.IsInRole("Admin"),
            ct
        );
        return NoContent();
    }
}
