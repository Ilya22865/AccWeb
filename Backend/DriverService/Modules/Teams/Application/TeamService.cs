using DriverService.Modules.Drivers.Domain;
using DriverService.Modules.Drivers.Infrastructure;
using DriverService.Modules.Notifications;
using DriverService.Modules.Races;
using DriverService.Modules.Teams.Contracts;
using DriverService.Modules.Teams.Domain;
using DriverService.Shared.Contracts;
using Microsoft.EntityFrameworkCore;
using Shared.Domain;

namespace DriverService.Modules.Teams.Application;

public class TeamService : ITeamService
{
    private readonly AppDbContext _context;
    private readonly IRaceDirectorClient _races;

    public TeamService(AppDbContext context, IRaceDirectorClient races)
    {
        _context = context;
        _races = races;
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

    private async Task EnsureNoActiveTeamAsync(int driverId, string message, CancellationToken ct)
    {
        var inTeam = await _context.TeamMembers.AnyAsync(
            m => m.DriverId == driverId && m.LeftAt == null,
            ct
        );
        if (inTeam)
            throw new ConflictException(message);
    }

    private async Task<Dictionary<int, string?>> GetRaceStatusesAsync(
        IEnumerable<int> raceIds,
        CancellationToken ct
    )
    {
        var ids = raceIds.Where(id => id > 0).Distinct().ToList();
        if (ids.Count == 0)
            return new Dictionary<int, string?>();

        var statuses = await _races.GetStatusesAsync(ids, ct);
        var result = ids.ToDictionary(id => id, _ => (string?)null);
        foreach (var (raceId, status) in statuses)
            result[raceId] = status;
        return result;
    }

    /// <summary>
    /// Убирает пилота из заявок команды на будущие гонки (пустую машину удаляет).
    /// Если гонка уже идёт, состав менять нельзя — выход запрещается.
    /// Завершённые, отменённые и удалённые гонки не трогаем.
    /// </summary>
    private async Task DetachDriverFromEntriesAsync(int teamId, int driverId, CancellationToken ct)
    {
        var entries = await _context
            .TeamEntries.Include(e => e.Drivers)
            .Where(e => e.TeamId == teamId && e.Drivers.Any(d => d.DriverId == driverId))
            .ToListAsync(ct);
        if (entries.Count == 0)
            return;

        var statuses = await GetRaceStatusesAsync(entries.Select(e => e.RaceId), ct);
        if (statuses.Values.Any(st => st == RaceStatuses.InProgress))
            throw new ConflictException(
                "Cannot leave the team: the driver is entered in a race that is in progress"
            );

        foreach (var entry in entries)
        {
            if (statuses[entry.RaceId] is not (RaceStatuses.Scheduled or RaceStatuses.RegistrationClosed))
                continue;

            if (entry.Drivers.Count == 1)
                _context.TeamEntries.Remove(entry);
            else
                _context.TeamEntryDrivers.RemoveRange(
                    entry.Drivers.Where(d => d.DriverId == driverId)
                );
        }
    }

    #endregion

    public async Task<PagedResponse<TeamResponse>> GetAllTeamsAsync(
        int page = 1,
        int pageSize = 20,
        string? search = null,
        CancellationToken ct = default
    )
    {
        page = page < 1 ? 1 : page;
        pageSize = pageSize < 1 ? 20 : (pageSize > 100 ? 100 : pageSize);

        var query = _context.Teams.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            var pattern = $"%{term}%";
            query = query.Where(t =>
                EF.Functions.ILike(t.Name, pattern) || EF.Functions.ILike(t.Tag, pattern)
            );
        }

        var totalCount = await query.CountAsync(ct);
        var items = await query
            .OrderBy(t => t.Id)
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
        await EnsureNoActiveTeamAsync(owner.Id, "You are already a member of a team", ct);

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
        await DetachDriverFromEntriesAsync(teamId, driverId, ct);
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
        await DetachDriverFromEntriesAsync(teamId, driver.Id, ct);
        await _context.SaveChangesAsync(ct);

        return team.ToResponse();
    }

    public async Task DeleteTeamAsync(int teamId, int authUserId, CancellationToken ct = default)
    {
        var driver = await GetCurrentDriverAsync(authUserId, ct);
        var team = await GetTeamOrThrowAsync(teamId, includeMembers: false, ct);

        team.EnsureOwner(driver.Id);

        // Заявки, участники и приглашения удаляются каскадом (FK ... ON DELETE CASCADE),
        // но если команда заявлена на идущую гонку, удалять её нельзя.
        var raceIds = await _context
            .TeamEntries.Where(e => e.TeamId == teamId)
            .Select(e => e.RaceId)
            .ToListAsync(ct);
        var statuses = await GetRaceStatusesAsync(raceIds, ct);
        if (statuses.Values.Any(st => st == RaceStatuses.InProgress))
            throw new ConflictException("Cannot delete the team while its race is in progress");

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
                tm.Driver.Country,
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
        await EnsureNoActiveTeamAsync(
            invitedDriverId,
            "Driver is already a member of another team",
            ct
        );

        var pending = await _context.TeamInvitations.FirstOrDefaultAsync(
            i =>
                i.TeamId == teamId
                && i.InvitedDriverId == invitedDriverId
                && i.Status == TeamInvitationStatus.Invited,
            ct
        );
        if (pending is not null)
        {
            if (!pending.IsExpired(DateTime.UtcNow))
                throw new ConflictException("Driver already has a pending invitation");

            // Просроченное закрываем отдельным сохранением: уникальный индекс
            // допускает только одно приглашение в статусе Invited на пару команда+пилот.
            pending.Expire();
            await _context.SaveChangesAsync(ct);
        }
        var invitation = TeamInvitation.Create(teamId, invitedDriverId, owner.Id);
        _context.TeamInvitations.Add(invitation);
        _context.Notifications.Add(
            Notification.Create(
                invitedDriverId,
                NotificationType.InvitationReceived,
                "Приглашение в команду",
                $"{owner.NickName} приглашает вас в команду {team.Name} [{team.Tag}]. Приглашение действует 7 дней.",
                teamId: teamId
            )
        );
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
        await EnsureNoActiveTeamAsync(
            invitedDriver.Id,
            "You are already a member of another team. Leave it first",
            ct
        );
        invitation.Accept();
        team.AddMember(invitedDriver.Id, TeamRole.Participant);
        _context.Notifications.Add(
            Notification.Create(
                invitation.InvitedByDriverId,
                NotificationType.InvitationAccepted,
                "Приглашение принято",
                $"{invitedDriver.NickName} вступил в команду {team.Name}",
                teamId: team.Id
            )
        );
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
        var teamName = await _context
            .Teams.Where(t => t.Id == invitation.TeamId)
            .Select(t => t.Name)
            .FirstOrDefaultAsync(ct);
        _context.Notifications.Add(
            Notification.Create(
                invitation.InvitedByDriverId,
                NotificationType.InvitationRejected,
                "Приглашение отклонено",
                $"{invitedDriver.NickName} отклонил приглашение в команду {teamName}",
                teamId: invitation.TeamId
            )
        );
        await _context.SaveChangesAsync(ct);
        return invitation.ToInvitationResponse();
    }

    public async Task<IReadOnlyList<MyInvitationResponse>> GetMyInvitationsAsync(
        int authUserId,
        CancellationToken ct = default
    )
    {
        var driver = await GetCurrentDriverAsync(authUserId, ct);
        var now = DateTime.UtcNow;

        return await _context
            .TeamInvitations.AsNoTracking()
            .Where(i =>
                i.InvitedDriverId == driver.Id
                && i.Status == TeamInvitationStatus.Invited
                && (i.ExpiresAt == null || i.ExpiresAt > now)
            )
            .OrderByDescending(i => i.CreatedAt)
            .Select(i => new MyInvitationResponse(
                i.Id,
                i.TeamId,
                i.Team.Name,
                i.Team.Tag,
                i.Team.AvatarUrl,
                i.InvitedByDriverId,
                i.InvitedByDriver.NickName,
                i.CreatedAt,
                i.ExpiresAt
            ))
            .ToListAsync(ct);
    }

    public async Task<IReadOnlyList<SentInvitationResponse>> GetSentInvitationsAsync(
        int teamId,
        int authUserId,
        CancellationToken ct = default
    )
    {
        var driver = await GetCurrentDriverAsync(authUserId, ct);
        var team = await GetTeamOrThrowAsync(teamId, includeMembers: false, ct);
        team.EnsureOwner(driver.Id);
        var now = DateTime.UtcNow;

        return await _context
            .TeamInvitations.AsNoTracking()
            .Where(i => i.TeamId == teamId)
            .OrderByDescending(i => i.CreatedAt)
            .Take(50)
            .Select(i => new SentInvitationResponse(
                i.Id,
                i.InvitedDriverId,
                i.InvitedDriver.NickName,
                i.Status == TeamInvitationStatus.Invited
                && i.ExpiresAt != null
                && i.ExpiresAt <= now
                    ? TeamInvitationStatus.Expired
                    : i.Status,
                i.CreatedAt,
                i.ExpiresAt,
                i.RespondedAt
            ))
            .ToListAsync(ct);
    }

    public async Task CancelInvitationAsync(
        int teamId,
        int invitationId,
        int authUserId,
        CancellationToken ct = default
    )
    {
        var driver = await GetCurrentDriverAsync(authUserId, ct);
        var team = await GetTeamOrThrowAsync(teamId, includeMembers: false, ct);
        team.EnsureOwner(driver.Id);

        var invitation =
            await _context.TeamInvitations.FirstOrDefaultAsync(
                i => i.Id == invitationId && i.TeamId == teamId,
                ct
            ) ?? throw new NotFoundException("Invitation not found");

        invitation.Cancel();
        await _context.SaveChangesAsync(ct);
    }
}
