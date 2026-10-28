using DriverService.Modules.Drivers.Domain;
using Shared.Domain;

namespace DriverService.Modules.Teams.Domain;

public enum TeamInvitationStatus
{
    Invited,
    Rejected,
    Accepted,
}

public class TeamInvitation : BaseEntity
{
    public int TeamId { get; private set; }
    public int InvitedDriverId { get; private set; }
    public int InvitedByDriverId { get; private set; }
    public DateTime? RespondedAt { get; private set; }
    public TeamInvitationStatus Status { get; private set; }

    public Team Team { get; private set; } = null!;
    public Driver InvitedDriver { get; private set; } = null!;
    public Driver InvitedByDriver { get; private set; } = null!;

    public static TeamInvitation Create(int teamId, int invitedDriverId, int invitedByDriverId)
    {
        return new TeamInvitation
        {
            TeamId = teamId,
            InvitedDriverId = invitedDriverId,
            InvitedByDriverId = invitedByDriverId,
        };
    }

    public void Accept()
    {
        if (Status != TeamInvitationStatus.Invited)
            throw new ConflictException("Invitation has already been processed");
        Status = TeamInvitationStatus.Accepted;
        RespondedAt = DateTime.UtcNow;
    }

    public void Reject()
    {
        if (Status != TeamInvitationStatus.Invited)
            throw new ConflictException("Invitation has already been processed");

        Status = TeamInvitationStatus.Rejected;
        RespondedAt = DateTime.UtcNow;
    }
}
