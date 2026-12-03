using RaceDirectorService.Application;
using RaceDirectorService.Contracts;
using RaceDirectorService.Domain;
using Shared.Auth;
using Shared.Domain;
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
        [FromQuery] RaceStatus? status = null,
        CancellationToken ct = default
    )
    {
        var races = await _raceService.GetAllAsync(page, pageSize, includeCancelled, status, ct);
        return Ok(races);
    }

    [HttpGet("{raceId:int}")]
    public async Task<ActionResult<RaceResponse>> GetById(
        [FromRoute] int raceId,
        CancellationToken ct = default
    )
    {
        var race = await _raceService.GetByIdAsync(raceId, ct);
        return race is null ? throw new NotFoundException("Race not found") : Ok(race);
    }

    [HttpGet("statuses")]
    public async Task<ActionResult<IReadOnlyDictionary<int, string>>> GetStatuses(
        [FromQuery] int[] ids,
        CancellationToken ct = default
    ) => Ok(await _raceService.GetStatusesAsync(ids, ct));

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

    [HttpGet("{raceId:int}/results")]
    public async Task<ActionResult<IReadOnlyList<RaceResultResponse>>> GetResults(
        [FromRoute] int raceId,
        CancellationToken ct = default
    ) => Ok(await _raceService.GetResultsAsync(raceId, ct));

    [Authorize]
    [HttpPost("{raceId:int}/registration/close")]
    public async Task<ActionResult<RaceResponse>> CloseRegistration(int raceId, CancellationToken ct = default) =>
        Ok(await _raceService.CloseRegistrationAsync(raceId, GetCurrentAuthUserId(), User.IsInRole("Admin"), ct));

    [Authorize]
    [HttpPost("{raceId:int}/registration/open")]
    public async Task<ActionResult<RaceResponse>> OpenRegistration(int raceId, CancellationToken ct = default) =>
        Ok(await _raceService.OpenRegistrationAsync(raceId, GetCurrentAuthUserId(), User.IsInRole("Admin"), ct));

    [Authorize]
    [HttpPost("{raceId:int}/start")]
    public async Task<ActionResult<RaceResponse>> Start(int raceId, CancellationToken ct = default) =>
        Ok(await _raceService.StartAsync(raceId, GetCurrentAuthUserId(), User.IsInRole("Admin"), ct));

    [Authorize]
    [HttpPost("{raceId:int}/cancel")]
    public async Task<ActionResult<RaceResponse>> Cancel(int raceId, CancellationToken ct = default) =>
        Ok(await _raceService.CancelAsync(raceId, GetCurrentAuthUserId(), User.IsInRole("Admin"), ct));

    [Authorize]
    [HttpPost("{raceId:int}/finish")]
    public async Task<ActionResult<RaceResponse>> Finish(
        int raceId,
        [FromBody] FinishRaceRequest request,
        CancellationToken ct = default
    ) => Ok(await _raceService.FinishAsync(raceId, GetCurrentAuthUserId(), User.IsInRole("Admin"), request, ct));
}
