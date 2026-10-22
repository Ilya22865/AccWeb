using DriverService.Modules.Drivers.Domain;
using Shared.Domain;

namespace DriverService.Modules.Teams.Domain;

public enum TeamRole
{
    Owner,
    Participant,
}

public class TeamMember : BaseEntity
{
    public int TeamId { get; private set; }
    public int DriverId { get; private set; }
    public TeamRole Role { get; private set; }
    public DateTime JoinedAt { get; private set; } = DateTime.UtcNow;
    public DateTime? LeftAt { get; private set; }

    public Team Team { get; private set; }
    public Driver Driver { get; private set; }
}
