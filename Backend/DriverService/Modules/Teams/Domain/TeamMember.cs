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

    public Team Team { get; private set; } = null!;
    public Driver Driver { get; private set; } = null!;

    internal static TeamMember Create(Team team, int driverId, TeamRole role)
    {
        return new TeamMember
        {
            Team = team,
            TeamId = team.Id,
            DriverId = driverId,
            Role = role,
        };
    }

    internal void ChangeRole(TeamRole newRole)
    {
        if (LeftAt is not null)
            throw new ConflictException(
                "Cannot change the role of a member who has left the team"
            );
        Role = newRole;
    }

    public void MarkAsLeft()
    {
        if (Role == TeamRole.Owner)
            throw new ConflictException("Owner cannot leave the team. Transfer ownership first.");

        if (LeftAt is not null)
            throw new ConflictException("Participant has already left the team");

        LeftAt = DateTime.UtcNow;
    }
}
