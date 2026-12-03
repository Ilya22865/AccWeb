using DriverService.Modules.Teams.Application;
using DriverService.Modules.Teams.Contracts;
using DriverService.Shared.Contracts;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shared.Auth;
using Shared.Domain;

namespace DriverService.Modules.Teams.Api;

[ApiController]
[Route("api/[controller]")]
public class TeamsController : ControllerBase
{
    private readonly ITeamService _teamService;
    private readonly ITeamEntryService _teamEntryService;

    public TeamsController(ITeamService teamService, ITeamEntryService teamEntryService)
    {
        _teamService = teamService;
        _teamEntryService = teamEntryService;
    }

    private int GetCurrentUserId() =>
        User.GetUserId() ?? throw new UnauthorizedAccessException("User ID is missing");

    [Authorize]
    [HttpGet("my")]
    public async Task<ActionResult<TeamResponse>> GetMyTeam(CancellationToken ct)
    {
        var teamResponse = await _teamService.GetMyTeamAsync(GetCurrentUserId(), ct);
        return teamResponse is null
            ? throw new NotFoundException("You are not a member of any team")
            : Ok(teamResponse);
    }

    [Authorize]
    [HttpGet("invitations")]
    public async Task<ActionResult<IReadOnlyList<MyInvitationResponse>>> GetMyInvitations(
        CancellationToken ct
    )
    {
        var invitationResponse = await _teamService.GetMyInvitationsAsync(GetCurrentUserId(), ct);
        return Ok(invitationResponse);
    }

    [HttpGet("{teamId:int}")]
    public async Task<ActionResult<TeamResponse>> GetTeamById(
        [FromRoute] int teamId,
        CancellationToken ct = default
    )
    {
        var team = await _teamService.GetTeamAsync(teamId, ct);
        return team is null ? throw new NotFoundException("Team not found") : Ok(team);
    }

    [Authorize]
    [HttpPost]
    public async Task<ActionResult<TeamResponse>> CreateTeam(
        [FromBody] CreateTeamRequest request,
        CancellationToken ct = default
    )
    {
        var team = await _teamService.CreateTeamAsync(GetCurrentUserId(), request, ct);
        return CreatedAtAction(nameof(GetTeamById), new { teamId = team.Id }, team);
    }

    [Authorize]
    [HttpPatch("{teamId:int}")]
    public async Task<ActionResult<TeamResponse>> UpdateTeam(
        [FromRoute] int teamId,
        [FromBody] UpdateTeamRequest request,
        CancellationToken ct = default
    )
    {
        var updatedTeam = await _teamService.UpdateTeamAsync(
            teamId,
            GetCurrentUserId(),
            request,
            ct
        );
        return Ok(updatedTeam);
    }

    [Authorize]
    [HttpDelete("{teamId:int}/members/{driverId:int}")]
    public async Task<ActionResult<TeamResponse>> RemoveMember(
        [FromRoute] int teamId,
        [FromRoute] int driverId,
        CancellationToken ct = default
    )
    {
        await _teamService.RemoveMemberAsync(teamId, GetCurrentUserId(), driverId, ct);
        return NoContent();
    }

    [HttpGet("{teamId:int}/members")]
    public async Task<ActionResult<PagedResponse<TeamMemberResponse>>> GetTeamMembers(
        [FromRoute] int teamId,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 10,
        CancellationToken ct = default
    )
    {
        var members = await _teamService.GetTeamMembersAsync(teamId, page, pageSize, ct);
        return Ok(members);
    }

    [HttpGet("{teamId:int}/entries")]
    public async Task<ActionResult<IReadOnlyList<TeamEntryResponse>>> GetEntries(
        [FromRoute] int teamId,
        [FromQuery] int? raceId,
        CancellationToken ct = default
    )
    {
        var entries = await _teamEntryService.GetEntriesAsync(teamId, raceId, ct);
        return Ok(entries);
    }

    [HttpGet("{teamId:int}/entries/{entryId:int}")]
    public async Task<ActionResult<TeamEntryResponse>> GetEntry(
        [FromRoute] int teamId,
        [FromRoute] int entryId,
        CancellationToken ct = default
    )
    {
        var entry = await _teamEntryService.GetEntryAsync(teamId, entryId, ct);
        return entry is null ? throw new NotFoundException("Entry not found") : Ok(entry);
    }

    [Authorize]
    [HttpPost("{teamId:int}/entries")]
    public async Task<ActionResult<TeamEntryResponse>> CreateEntry(
        [FromRoute] int teamId,
        [FromBody] CreateTeamEntryRequest request,
        CancellationToken ct = default
    )
    {
        var entry = await _teamEntryService.CreateEntryAsync(
            teamId,
            GetCurrentUserId(),
            request,
            ct
        );
        return CreatedAtAction(
            nameof(GetEntry),
            new { teamId, entryId = entry.Id },
            entry
        );
    }

    [Authorize]
    [HttpPut("{teamId:int}/entries/{entryId:int}")]
    public async Task<ActionResult<TeamEntryResponse>> UpdateEntry(
        [FromRoute] int teamId,
        [FromRoute] int entryId,
        [FromBody] UpdateTeamEntryRequest request,
        CancellationToken ct = default
    )
    {
        var entry = await _teamEntryService.UpdateEntryAsync(
            teamId,
            entryId,
            GetCurrentUserId(),
            request,
            ct
        );
        return Ok(entry);
    }

    [Authorize]
    [HttpDelete("{teamId:int}/entries/{entryId:int}")]
    public async Task<IActionResult> DeleteEntry(
        [FromRoute] int teamId,
        [FromRoute] int entryId,
        CancellationToken ct = default
    )
    {
        await _teamEntryService.DeleteEntryAsync(teamId, entryId, GetCurrentUserId(), ct);
        return NoContent();
    }

    [Authorize]
    [HttpPatch("{teamId:int}/owner")]
    public async Task<ActionResult<TeamResponse>> TransferOwnership(
        [FromRoute] int teamId,
        [FromBody] TransferOwnershipRequest request,
        CancellationToken ct = default
    )
    {
        var team = await _teamService.TransferOwnershipAsync(
            teamId,
            GetCurrentUserId(),
            request.NewOwnerDriverId,
            ct
        );
        return Ok(team);
    }

    [Authorize]
    [HttpPost("{teamId:int}/invitations")]
    public async Task<IActionResult> SendInvitation(
        [FromRoute] int teamId,
        [FromBody] SendInvitationRequest request,
        CancellationToken ct = default
    )
    {
        await _teamService.SendInvitationToTeamAsync(
            teamId,
            GetCurrentUserId(),
            request.InvitedDriverId,
            ct
        );
        return NoContent();
    }

    [HttpGet("entries")]
    public async Task<ActionResult<IReadOnlyList<TeamEntryResponse>>> GetEntriesForRace(
        [FromQuery] int raceId,
        CancellationToken ct = default
    )
    {
        if (raceId <= 0)
            return BadRequest(new { message = "raceId must be positive" });

        var entries = await _teamEntryService.GetEntriesForRaceAsync(raceId, ct);
        return Ok(entries);
    }

    [HttpGet]
    public async Task<ActionResult<PagedResponse<TeamResponse>>> GetAllTeams(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        [FromQuery] string? search = null,
        CancellationToken ct = default
    )
    {
        var teams = await _teamService.GetAllTeamsAsync(page, pageSize, search, ct);
        return Ok(teams);
    }

    [Authorize]
    [HttpGet("{teamId:int}/invitations")]
    public async Task<ActionResult<IReadOnlyList<SentInvitationResponse>>> GetSentInvitations(
        [FromRoute] int teamId,
        CancellationToken ct = default
    ) => Ok(await _teamService.GetSentInvitationsAsync(teamId, GetCurrentUserId(), ct));

    [Authorize]
    [HttpDelete("{teamId:int}/invitations/{invitationId:int}")]
    public async Task<IActionResult> CancelInvitation(
        [FromRoute] int teamId,
        [FromRoute] int invitationId,
        CancellationToken ct = default
    )
    {
        await _teamService.CancelInvitationAsync(teamId, invitationId, GetCurrentUserId(), ct);
        return NoContent();
    }

    [Authorize]
    [HttpPatch("invitations/{invitationId:int}")]
    public async Task<IActionResult> UpdateInvitation(
        [FromRoute] int invitationId,
        [FromBody] UpdateInvitationRequest request,
        CancellationToken ct = default
    )
    {
        if (request.Status == Domain.TeamInvitationStatus.Accepted)
            await _teamService.AcceptInvitationAsync(invitationId, GetCurrentUserId(), ct);
        else if (request.Status == Domain.TeamInvitationStatus.Rejected)
            await _teamService.RejectInvitationAsync(invitationId, GetCurrentUserId(), ct);
        else
            return BadRequest(new { message = "Status must be 'accepted' or 'rejected'" });
        return NoContent();
    }

    [Authorize]
    [HttpPatch("{teamId:int}/leave")]
    public async Task<IActionResult> LeaveTeam(
        [FromRoute] int teamId,
        CancellationToken ct = default
    )
    {
        await _teamService.LeaveTeamAsync(teamId, GetCurrentUserId(), ct);
        return NoContent();
    }

    [Authorize]
    [HttpDelete("{teamId:int}")]
    public async Task<IActionResult> DeleteTeam(
        [FromRoute] int teamId,
        CancellationToken ct = default
    )
    {
        await _teamService.DeleteTeamAsync(teamId, GetCurrentUserId(), ct);
        return NoContent();
    }
}
