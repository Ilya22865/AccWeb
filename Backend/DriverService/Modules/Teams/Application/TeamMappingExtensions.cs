using DriverService.Modules.Teams.Contracts;
using DriverService.Modules.Teams.Domain;

namespace DriverService.Modules.Teams.Application;

public static class TeamMappingExtensions
{
    public static TeamResponse ToResponse(this Team team)
    {
        return new TeamResponse(
            team.Id,
            team.Name,
            team.Tag,
            team.AvatarUrl,
            team.RacesCount,
            team.AverageRating,
            team.OwnerId
        );
    }

    public static TeamMemberResponse ToMemberResponse(this TeamMember teamMember)
    {
        return new TeamMemberResponse(
            teamMember.Id,
            teamMember.TeamId,
            teamMember.DriverId,
            teamMember.Driver.NickName,
            teamMember.Driver.FullName,
            teamMember.Driver.Country?.ToUpperInvariant(),
            teamMember.Driver.AvatarUrl,
            teamMember.Driver.Rating,
            teamMember.Role,
            teamMember.JoinedAt,
            teamMember.LeftAt
        );
    }

    public static TeamInvitationResponse ToInvitationResponse(this TeamInvitation teamInvitation)
    {
        return new TeamInvitationResponse(
            teamInvitation.Id,
            teamInvitation.TeamId,
            teamInvitation.InvitedDriverId,
            teamInvitation.InvitedByDriverId,
            teamInvitation.RespondedAt,
            teamInvitation.Status
        );
    }

    public static TeamEntryResponse ToEntryResponse(this TeamEntry teamEntry)
    {
        return new TeamEntryResponse(
            teamEntry.Id,
            teamEntry.TeamId,
            teamEntry.Team?.Name ?? string.Empty,
            teamEntry.Team?.Tag ?? string.Empty,
            teamEntry.RaceId,
            teamEntry.Slot,
            teamEntry.Name,
            teamEntry.CarNumber,
            teamEntry
                .Drivers.Select(d => new TeamEntryDriverResponse(
                    d.DriverId,
                    d.Driver.AuthUserId,
                    d.Driver.NickName,
                    d.Driver.FullName,
                    d.Driver.Country?.ToUpperInvariant(),
                    d.Driver.AvatarUrl,
                    d.Driver.Rating
                ))
                .ToList()
        );
    }
}
