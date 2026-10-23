using DriverService.Modules.Drivers.Domain;
using Microsoft.EntityFrameworkCore;
using Shared.Domain;

namespace DriverService.Modules.Teams.Domain;

[Index(nameof(Tag), IsUnique = true)]
[Index(nameof(Name), IsUnique = true)]
public class Team : BaseEntity
{
    private readonly List<TeamMember> _members = new();
    public IReadOnlyCollection<TeamMember> Members => _members.AsReadOnly();
    public string Name { get; private set; } = null!;
    public string Tag { get; private set; } = null!;
    public string? AvatarUrl { get; set; }
    public int RacesCount { get; set; }
    public double AverageRating { get; set; } = 500;
    public int OwnerId { get; private set; }

    public Driver Owner { get; private set; } = null!;
}
