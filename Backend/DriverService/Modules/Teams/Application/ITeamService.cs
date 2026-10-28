using DriverService.Modules.Teams.Contracts;
using DriverService.Shared.Contracts;

namespace DriverService.Modules.Teams.Application;

public interface ITeamService
{
    Task<PagedResponse<TeamResponse>> GetAllTeamsAsync(
        int page = 1,
        int pageSize = 20,
        CancellationToken ct = default
    );
    Task<TeamResponse?> GetTeamAsync(int teamId, CancellationToken ct = default);
    Task<TeamResponse> CreateTeamAsync(
        int authUserId,
        CreateTeamRequest request,
        CancellationToken ct = default
    );
    Task<TeamResponse?> RenameTeamAsync(
        int teamId,
        int authUserId,
        string name,
        CancellationToken ct = default
    );
    Task<TeamResponse?> ChangeTagAsync(
        int teamId,
        int authUserId,
        string tag,
        CancellationToken ct = default
    );
    Task<TeamResponse?> ChangeAvatarAsync(
        int teamId,
        int authUserId,
        string avatarUrl,
        CancellationToken ct = default
    );
    Task<TeamResponse?> RemoveMemberAsync(
        int teamId,
        int authUserId,
        int driverId,
        CancellationToken ct = default
    );

    Task<PagedResponse<TeamMemberResponse>> GetTeamMembersAsync(
        int teamId,
        int page = 1,
        int pageSize = 10,
        CancellationToken ct = default
    );

    Task<TeamResponse?> TransferOwnershipAsync(
        int teamId,
        int authUserId,
        int newOwnerDriverId,
        CancellationToken ct = default
    );

    Task<TeamInvitationResponse> SendInvitationToTeamAsync(
        int teamId,
        int authUserId,
        int invitedDriverId,
        CancellationToken ct = default
    );
    Task<TeamInvitationResponse> AcceptInvitationAsync(
        int invitationId,
        int authUserId,
        CancellationToken ct = default
    );
    Task<TeamInvitationResponse> RejectInvitationAsync(
        int invitationId,
        int authUserId,
        CancellationToken ct = default
    );
    Task<IReadOnlyList<MyInvitationResponse>> GetMyInvitationsAsync(
        int authUserId,
        CancellationToken ct = default
    );
    Task<TeamResponse?> LeaveTeamAsync(int teamId, int authUserId, CancellationToken ct = default);
    Task<TeamResponse?> DeleteTeamAsync(int teamId, int authUserId, CancellationToken ct = default);
    Task<TeamResponse?> GetMyTeamAsync(int authUserId, CancellationToken ct = default);
}
