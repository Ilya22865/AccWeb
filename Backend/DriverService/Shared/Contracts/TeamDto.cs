using System.ComponentModel.DataAnnotations;
using DriverService.Modules.Teams.Domain;

namespace DriverService.Modules.Teams.Contracts;

public record TeamResponse(
    int Id,
    string Name,
    string Tag,
    string? AvatarUrl,
    int RacesCount,
    double AverageRating,
    int OwnerId
);

public record TeamMemberResponse(
    int Id,
    int TeamId,
    int DriverId,
    TeamRole Role,
    DateTime JoinedAt,
    DateTime? LeftAt
);

public record TeamInvitationResponse(
    int Id,
    int TeamId,
    int InvitedDriverId,
    int InvitedByDriverId,
    DateTime? RespondedAt,
    TeamInvitationStatus Status
);

public record MyInvitationResponse(
    int Id,
    int TeamId,
    string TeamName,
    string TeamTag,
    string? TeamAvatarUrl,
    int InvitedByDriverId,
    string InvitedByNickName,
    DateTime CreatedAt
);

public class CreateTeamRequest
{
    [Required]
    [MaxLength(40)]
    public string Name { get; set; } = null!;

    [Required]
    [MaxLength(3)]
    [RegularExpression(@"^[A-Za-z]{3}$")]
    public string Tag { get; set; } = null!;
}
