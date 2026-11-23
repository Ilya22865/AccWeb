using DriverService.Modules.Drivers.Domain;
using DriverService.Modules.Drivers.Infrastructure;
using DriverService.Modules.Teams.Contracts;
using DriverService.Modules.Teams.Domain;
using DriverService.Shared.Contracts;
using Microsoft.EntityFrameworkCore;
using Shared.Domain;

namespace DriverService.Modules.Teams.Application;

public class TeamService : ITeamService
{
    private readonly AppDbContext _context;

    public TeamService(AppDbContext context)
    {
        _context = context;
    }

    #region Вспомогательные методы (DRY)

    private async Task<Driver> GetCurrentDriverAsync(int authUserId, CancellationToken ct)
    {
        var driver = await _context.Drivers.FirstOrDefaultAsync(
            d => d.AuthUserId == authUserId,
            ct
        );

        if (driver is null)
            throw new NotFoundException("Driver profile not found");

        return driver;
    }

    private async Task<Team> GetTeamOrThrowAsync(
        int teamId,
        bool includeMembers,
        CancellationToken ct
    )
    {
        var query = _context.Teams.AsQueryable();

        if (includeMembers)
            query = query.Include(t => t.Members);

        var team = await query.FirstOrDefaultAsync(t => t.Id == teamId, ct);
        if (team is null)
            throw new NotFoundException("Team not found");

        return team;
    }

    private async Task EnsureNameUniqueAsync(int teamId, string name, CancellationToken ct)
    {
        bool nameExists = await _context.Teams.AnyAsync(
            t => t.Name == name.Trim() && t.Id != teamId,
            ct
        );
        if (nameExists)
            throw new ConflictException($"Team with name {name} already exists");
    }

    private async Task EnsureTagUniqueAsync(int teamId, string tag, CancellationToken ct)
    {
        bool tagExists = await _context.Teams.AnyAsync(
            t => t.Tag == tag.Trim().ToUpperInvariant() && t.Id != teamId,
            ct
        );
        if (tagExists)
            throw new ConflictException($"Team with tag {tag} already exists");
    }

    #endregion

    public async Task<PagedResponse<TeamResponse>> GetAllTeamsAsync(
        int page = 1,
        int pageSize = 20,
        CancellationToken ct = default
    )
    {
        page = page < 1 ? 1 : page;
        pageSize = pageSize < 1 ? 20 : (pageSize > 100 ? 100 : pageSize);

        var totalCount = await _context.Teams.CountAsync(ct);
        var items = await _context
            .Teams.OrderBy(t => t.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(t => t.ToResponse())
            .ToListAsync(ct);

        var totalPages = (int)Math.Ceiling(totalCount / (double)pageSize);
        return new PagedResponse<TeamResponse>(items, page, pageSize, totalCount, totalPages);
    }

    public async Task<TeamResponse?> GetTeamAsync(int teamId, CancellationToken ct = default)
    {
        var team = await _context.Teams.FirstOrDefaultAsync(t => t.Id == teamId, ct);
        return team?.ToResponse();
    }

    public async Task<TeamResponse> CreateTeamAsync(
        int authUserId,
        CreateTeamRequest request,
        CancellationToken ct = default
    )
    {
        var owner = await GetCurrentDriverAsync(authUserId, ct);

        var trimmedName = request.Name.Trim();
        var normTag = request.Tag.Trim().ToUpperInvariant();

        bool nameOrTagExists = await _context.Teams.AnyAsync(
            t => t.Name == trimmedName || t.Tag == normTag,
            ct
        );
        if (nameOrTagExists)
            throw new ConflictException(
                $"Team with name {trimmedName} or tag {normTag} already exists"
            );

        Team team = Team.Create(request.Name, request.Tag, owner);

        _context.Teams.Add(team);
        await _context.SaveChangesAsync(ct);

        return team.ToResponse();
    }

    public async Task<TeamResponse?> UpdateTeamAsync(
        int teamId,
        int authUserId,
        UpdateTeamRequest request,
        CancellationToken ct = default
    )
    {
        var driver = await GetCurrentDriverAsync(authUserId, ct);
        var team = await GetTeamOrThrowAsync(teamId, includeMembers: false, ct);

        // Проверяем владельца до запросов уникальности, иначе не-владелец
        // может узнать, занято ли имя/тег (409 вместо 403).
        team.EnsureOwner(driver.Id);

        if (request.Name is not null)
        {
            await EnsureNameUniqueAsync(teamId, request.Name, ct);
            team.Rename(request.Name, driver.Id);
        }
        if (request.Tag is not null)
        {
            await EnsureTagUniqueAsync(teamId, request.Tag, ct);
            team.ChangeTag(request.Tag, driver.Id);
        }

        if (request.AvatarUrl is not null)
        {
            team.ChangeAvatar(request.AvatarUrl, driver.Id);
        }
        await _context.SaveChangesAsync(ct);
        return team.ToResponse();
    }

    public async Task<TeamResponse?> RemoveMemberAsync(
        int teamId,
        int authUserId,
        int driverId,
        CancellationToken ct = default
    )
    {
        var driver = await GetCurrentDriverAsync(authUserId, ct);
        var team = await GetTeamOrThrowAsync(teamId, includeMembers: true, ct);

        team.RemoveMember(driverId, driver.Id);
        await _context.SaveChangesAsync(ct);

        return team.ToResponse();
    }

    public async Task<TeamResponse?> TransferOwnershipAsync(
        int teamId,
        int authUserId,
        int newOwnerDriverId,
        CancellationToken ct = default
    )
    {
        var driver = await GetCurrentDriverAsync(authUserId, ct);
        var team = await GetTeamOrThrowAsync(teamId, includeMembers: true, ct);

        team.TransferOwnership(newOwnerDriverId, driver.Id);
        await _context.SaveChangesAsync(ct);

        return team.ToResponse();
    }

    public async Task<TeamResponse?> LeaveTeamAsync(
        int teamId,
        int authUserId,
        CancellationToken ct = default
    )
    {
        var driver = await GetCurrentDriverAsync(authUserId, ct);
        var team = await GetTeamOrThrowAsync(teamId, includeMembers: true, ct);

        team.LeaveMemberFromTheTeam(driver.Id);
        await _context.SaveChangesAsync(ct);

        return team.ToResponse();
    }

    public async Task DeleteTeamAsync(int teamId, int authUserId, CancellationToken ct = default)
    {
        var driver = await GetCurrentDriverAsync(authUserId, ct);
        var team = await GetTeamOrThrowAsync(teamId, includeMembers: false, ct);

        team.EnsureOwner(driver.Id);

        _context.Teams.Remove(team);
        await _context.SaveChangesAsync(ct);
    }

    public async Task<TeamResponse?> GetMyTeamAsync(int authUserId, CancellationToken ct = default)
    {
        var driver = await GetCurrentDriverAsync(authUserId, ct);
        var activeMember = await _context
            .TeamMembers.Include(tm => tm.Team)
            .FirstOrDefaultAsync(tm => tm.DriverId == driver.Id && tm.LeftAt == null, ct);

        if (activeMember is null)
            return null;

        return activeMember.Team.ToResponse();
    }

    public async Task<PagedResponse<TeamMemberResponse>> GetTeamMembersAsync(
        int teamId,
        int page = 1,
        int pageSize = 10,
        CancellationToken ct = default
    )
    {
        page = page < 1 ? 1 : page;
        pageSize = pageSize < 1 ? 10 : (pageSize > 100 ? 100 : pageSize);

        var teamExists = await _context.Teams.AnyAsync(t => t.Id == teamId, ct);
        if (!teamExists)
            throw new NotFoundException("Team not found");

        var query = _context
            .TeamMembers.AsNoTracking()
            .Where(tm => tm.TeamId == teamId && tm.LeftAt == null);

        var totalCount = await query.CountAsync(ct);
        var items = await query
            .OrderBy(tm => tm.Role)
            .ThenBy(tm => tm.JoinedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(tm => new TeamMemberResponse(
                tm.Id,
                tm.TeamId,
                tm.DriverId,
                tm.Driver.NickName,
                tm.Driver.FullName,
                tm.Driver.AvatarUrl,
                tm.Driver.Rating,
                tm.Role,
                tm.JoinedAt,
                tm.LeftAt
            ))
            .ToListAsync(ct);

        var totalPages = (int)Math.Ceiling(totalCount / (double)pageSize);
        return new PagedResponse<TeamMemberResponse>(items, page, pageSize, totalCount, totalPages);
    }

    public async Task<TeamInvitationResponse> SendInvitationToTeamAsync(
        int teamId,
        int authUserId,
        int invitedDriverId,
        CancellationToken ct = default
    )
    {
        var owner = await GetCurrentDriverAsync(authUserId, ct);
        var team = await GetTeamOrThrowAsync(teamId, includeMembers: true, ct);
        team.EnsureOwner(owner.Id);
        if (team.Members.Any(m => m.DriverId == invitedDriverId && m.LeftAt is null))
            throw new ConflictException("Driver is already a member of the team");
        var driverExists = await _context.Drivers.AnyAsync(d => d.Id == invitedDriverId, ct);
        if (!driverExists)
            throw new NotFoundException("Driver not found");
        var alreadyInvited = await _context.TeamInvitations.AnyAsync(
            i =>
                i.TeamId == teamId
                && i.InvitedDriverId == invitedDriverId
                && i.Status == TeamInvitationStatus.Invited,
            ct
        );
        if (alreadyInvited)
            throw new ConflictException("Driver already has a pending invitation");
        var invitation = TeamInvitation.Create(teamId, invitedDriverId, owner.Id);
        _context.TeamInvitations.Add(invitation);
        await _context.SaveChangesAsync(ct);
        return invitation.ToInvitationResponse();
    }

    public async Task<TeamInvitationResponse> AcceptInvitationAsync(
        int invitationId,
        int authUserId,
        CancellationToken ct = default
    )
    {
        var invitedDriver = await GetCurrentDriverAsync(authUserId, ct);
        var invitation =
            await _context.TeamInvitations.FirstOrDefaultAsync(ti => ti.Id == invitationId, ct)
            ?? throw new NotFoundException("Invitation not found");
        if (invitation.InvitedDriverId != invitedDriver.Id)
            throw new ForbiddenException("This invitation belongs to another driver");

        var team = await GetTeamOrThrowAsync(invitation.TeamId, includeMembers: true, ct);
        if (team.Members.Any(m => m.DriverId == invitedDriver.Id && m.LeftAt is null))
            throw new ConflictException("You are already a member of this team");
        invitation.Accept();
        team.AddMember(invitedDriver.Id, TeamRole.Participant);
        await _context.SaveChangesAsync(ct);
        return invitation.ToInvitationResponse();
    }

    public async Task<TeamInvitationResponse> RejectInvitationAsync(
        int invitationId,
        int authUserId,
        CancellationToken ct = default
    )
    {
        var invitedDriver = await GetCurrentDriverAsync(authUserId, ct);
        var invitation =
            await _context.TeamInvitations.FirstOrDefaultAsync(ti => ti.Id == invitationId, ct)
            ?? throw new NotFoundException("Invitation not found");
        if (invitation.InvitedDriverId != invitedDriver.Id)
            throw new ForbiddenException("This invitation belongs to another driver");
        invitation.Reject();
        await _context.SaveChangesAsync(ct);
        return invitation.ToInvitationResponse();
    }

    public async Task<IReadOnlyList<MyInvitationResponse>> GetMyInvitationsAsync(
        int authUserId,
        CancellationToken ct = default
    )
    {
        var driver = await GetCurrentDriverAsync(authUserId, ct);

        return await _context
            .TeamInvitations.AsNoTracking()
            .Where(i => i.InvitedDriverId == driver.Id && i.Status == TeamInvitationStatus.Invited)
            .OrderByDescending(i => i.CreatedAt)
            .Select(i => new MyInvitationResponse(
                i.Id,
                i.TeamId,
                i.Team.Name,
                i.Team.Tag,
                i.Team.AvatarUrl,
                i.InvitedByDriverId,
                i.InvitedByDriver.NickName,
                i.CreatedAt
            ))
            .ToListAsync(ct);
    }
}
