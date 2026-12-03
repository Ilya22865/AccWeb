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
    string NickName,
    string? FullName,
    string? Country,
    string? AvatarUrl,
    int Rating,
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
    DateTime CreatedAt,
    DateTime? ExpiresAt
);

public record SentInvitationResponse(
    int Id,
    int InvitedDriverId,
    string InvitedNickName,
    TeamInvitationStatus Status,
    DateTime CreatedAt,
    DateTime? ExpiresAt,
    DateTime? RespondedAt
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

public class UpdateTeamRequest
{
    [MaxLength(40)]
    public string? Name { get; set; }

    [MaxLength(3)]
    [RegularExpression(@"^[A-Za-z]{3}$")]
    public string? Tag { get; set; }

    [Url]
    [MaxLength(2048)]
    public string? AvatarUrl { get; set; }
}

public class TransferOwnershipRequest
{
    [Range(1, int.MaxValue)]
    public int NewOwnerDriverId { get; set; }
}

public class SendInvitationRequest
{
    [Range(1, int.MaxValue)]
    public int InvitedDriverId { get; set; }
}

public class UpdateInvitationRequest
{
    public TeamInvitationStatus Status { get; set; }
}

public record TeamEntryDriverResponse(
    int DriverId,
    int AuthUserId,
    string NickName,
    string? FullName,
    string? Country,
    string? AvatarUrl,
    int Rating
);

public record TeamEntryResponse(
    int Id,
    int TeamId,
    string TeamName,
    string TeamTag,
    int RaceId,
    int Slot,
    string Name,
    string? CarNumber,
    IReadOnlyList<TeamEntryDriverResponse> Drivers
);

public class CreateTeamEntryRequest
{
    [Range(1, int.MaxValue)]
    public int RaceId { get; set; }

    [Range(1, 2)]
    public int? Slot { get; set; }

    [MaxLength(40)]
    public string? Name { get; set; }

    [MaxLength(10)]
    public string? CarNumber { get; set; }

    [Required]
    public List<int> DriverIds { get; set; } = new();
}

public class UpdateTeamEntryRequest
{
    [MaxLength(40)]
    public string? Name { get; set; }

    [MaxLength(10)]
    public string? CarNumber { get; set; }

    public List<int>? DriverIds { get; set; }
}
