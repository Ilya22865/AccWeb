using DriverService.Modules.Drivers.Domain;
using Shared.Domain;

namespace DriverService.Modules.Teams.Domain;

public enum TeamInvitationStatus
{
    Invited,
    Rejected,
    Allowed,
}

public class TeamInvitation : BaseEntity
{
    public int TeamId { get; private set; }
    public int InvitedDriverId { get; private set; }
    public int InvitedByDriverId { get; private set; }
    public DateTime? ResponsedAt { get; private set; }
    public TeamInvitationStatus Status { get; private set; }

    public Team Team { get; private set; }
    public Driver InvitedDriver { get; private set; }
    public Driver InvitedByDriver { get; private set; }
}
