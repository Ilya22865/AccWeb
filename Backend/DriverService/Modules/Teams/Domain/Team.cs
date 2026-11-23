using DriverService.Modules.Drivers.Domain;
using Microsoft.EntityFrameworkCore;
using Shared.Domain;

namespace DriverService.Modules.Teams.Domain;

[Index(nameof(Tag), IsUnique = true)]
[Index(nameof(Name), IsUnique = true)]
public class Team : BaseEntity
{
    public const string DefaultAvatarUrl =
        "https://www.svgrepo.com/show/452030/avatar-default.svg";

    private readonly List<TeamMember> _members = new();
    public IReadOnlyCollection<TeamMember> Members => _members.AsReadOnly();
    public string Name { get; private set; } = null!;
    public string Tag { get; private set; } = null!;
    public string AvatarUrl { get; private set; } = DefaultAvatarUrl;
    public int RacesCount { get; set; }
    public double AverageRating { get; set; } = 500;
    public int OwnerId { get; private set; }

    public Driver Owner { get; private set; } = null!;

    public static Team Create(string name, string tag, Driver owner)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new DomainException("Team name cannot be empty");
        if (string.IsNullOrWhiteSpace(tag))
            throw new DomainException("Team tag cannot be empty");

        var team = new Team
        {
            Name = name.Trim(),
            Tag = tag.Trim().ToUpperInvariant(),
            Owner = owner,
            OwnerId = owner.Id,
        };

        team.AddMember(owner.Id, TeamRole.Owner);
        return team;
    }

    public TeamMember AddMember(int driverId, TeamRole role)
    {
        if (driverId <= 0)
            throw new DomainException("Driver id must be positive");
        if (_members.Any(m => m.DriverId == driverId && m.LeftAt is null))
            throw new ConflictException("Driver is already an active member of the team");

        var member = TeamMember.Create(this, driverId, role);
        _members.Add(member);
        return member;
    }

    public void LeaveMemberFromTheTeam(int driverId)
    {
        if (OwnerId == driverId)
            throw new ConflictException("Owner cannot leave the team. Transfer ownership first.");

        var activeMember = _members.FirstOrDefault(m =>
            m.DriverId == driverId && m.LeftAt == null
        );
        if (activeMember is not null)
        {
            activeMember.MarkAsLeft();
            return;
        }

        if (_members.Any(m => m.DriverId == driverId))
            throw new ConflictException("Driver has already left the team");

        throw new NotFoundException("Driver is not a member of the team");
    }

    public void TransferOwnership(int driverId, int actorDriverId)
    {
        if (OwnerId != actorDriverId)
            throw new ForbiddenException("Only the team owner can transfer ownership");
        if (driverId == actorDriverId)
            throw new ConflictException("You are already the owner of this team");

        var newOwner =
            _members.FirstOrDefault(m => m.DriverId == driverId && m.LeftAt == null)
            ?? throw new NotFoundException("Driver is not an active member of the team");
        var oldOwner =
            _members.FirstOrDefault(m => m.DriverId == actorDriverId && m.LeftAt == null)
            ?? throw new InvalidOperationException("Current owner is not a member of the team");

        newOwner.ChangeRole(TeamRole.Owner);
        oldOwner.ChangeRole(TeamRole.Participant);
        OwnerId = driverId;
    }

    public void RemoveMember(int driverId, int actorDriverId)
    {
        if (OwnerId != actorDriverId)
            throw new ForbiddenException("Only the team owner can remove members");

        if (OwnerId == driverId)
            throw new ConflictException(
                "Owner cannot remove themselves. Transfer ownership or delete the team"
            );

        var activeMember = _members.FirstOrDefault(m =>
            m.DriverId == driverId && m.LeftAt == null
        );
        if (activeMember is not null)
        {
            activeMember.MarkAsLeft();
            return;
        }

        if (_members.Any(m => m.DriverId == driverId))
            throw new ConflictException("Driver has already left the team");

        throw new NotFoundException("Driver is not a member of the team");
    }

    public void Rename(string name, int actorDriverId)
    {
        if (OwnerId != actorDriverId)
            throw new ForbiddenException("Only the team owner can rename the team");

        if (string.IsNullOrWhiteSpace(name))
            throw new DomainException("Team name cannot be empty");

        var trimmedName = name.Trim();
        if (Name.Equals(trimmedName, StringComparison.Ordinal))
            return;

        Name = trimmedName;
    }

    public void ChangeTag(string tag, int actorDriverId)
    {
        if (OwnerId != actorDriverId)
            throw new ForbiddenException("Only the team owner can change the team tag");

        if (string.IsNullOrWhiteSpace(tag))
            throw new DomainException("Team tag cannot be empty");

        var trimmedTag = tag.Trim().ToUpperInvariant();
        if (Tag.Equals(trimmedTag, StringComparison.Ordinal))
            return;

        Tag = trimmedTag;
    }

    public void ChangeAvatar(string avatarUrl, int actorDriverId)
    {
        if (OwnerId != actorDriverId)
            throw new ForbiddenException("Only the team owner can change the team avatar");
        if (string.IsNullOrWhiteSpace(avatarUrl))
            throw new DomainException("Avatar URL cannot be empty");
        if (AvatarUrl.Equals(avatarUrl, StringComparison.Ordinal))
            return;

        AvatarUrl = avatarUrl;
    }

    public void EnsureOwner(int actorDriverId)
    {
        if (OwnerId != actorDriverId)
            throw new ForbiddenException("Only the team owner can perform this action");
    }
}
