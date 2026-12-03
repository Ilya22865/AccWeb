using DriverService.Modules.Teams.Contracts;
using DriverService.Shared.Contracts;

namespace DriverService.Modules.Teams.Application;

public interface ITeamService
{
    Task<PagedResponse<TeamResponse>> GetAllTeamsAsync(
        int page = 1,
        int pageSize = 20,
        string? search = null,
        CancellationToken ct = default
    );
    Task<TeamResponse?> GetTeamAsync(int teamId, CancellationToken ct = default);
    Task<TeamResponse> CreateTeamAsync(
        int authUserId,
        CreateTeamRequest request,
        CancellationToken ct = default
    );
    Task<TeamResponse?> UpdateTeamAsync(
        int teamId,
        int authUserId,
        UpdateTeamRequest request,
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
    Task<IReadOnlyList<SentInvitationResponse>> GetSentInvitationsAsync(
        int teamId,
        int authUserId,
        CancellationToken ct = default
    );
    Task CancelInvitationAsync(
        int teamId,
        int invitationId,
        int authUserId,
        CancellationToken ct = default
    );
    Task<IReadOnlyList<MyInvitationResponse>> GetMyInvitationsAsync(
        int authUserId,
        CancellationToken ct = default
    );
    Task<TeamResponse?> LeaveTeamAsync(int teamId, int authUserId, CancellationToken ct = default);
    Task DeleteTeamAsync(int teamId, int authUserId, CancellationToken ct = default);
    Task<TeamResponse?> GetMyTeamAsync(int authUserId, CancellationToken ct = default);
}
