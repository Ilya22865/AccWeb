using System.ComponentModel.DataAnnotations;
using DriverService.Modules.Drivers.Domain;

namespace DriverService.Modules.Drivers.Contracts;

public record ProfileResponse(
    int Id,
    string? FullName,
    string NickName,
    string? Country,
    string? AvatarUrl,
    int Rating,
    DriverRank Rank,
    int RacesCount,
    int WinsCount,
    int TopTenCount,
    int PodiumsCount
);

public record RatingResponse(
    int Rating,
    DriverRank Rank,
    int RacesCount,
    int WinsCount,
    int TopTenCount,
    int PodiumsCount
);

public record RatingHistoryResponse(
    int Id,
    int RaceId,
    int Position,
    int OldRating,
    int NewRating,
    int RatingDelta,
    DateTime CreatedAt
);

public record PagedResponse<T>(
    IReadOnlyList<T> Items,
    int Page,
    int PageSize,
    int TotalCount,
    int TotalPages
);

public class UpdateProfileRequest
{
    [Required]
    [RegularExpression(@"^[А-Яа-яA-Za-z]+\s[А-Яа-яA-Za-z]+$", ErrorMessage = "Имя и фамилия в формате 'Имя Фамилия'")]
    public string FullName { get; set; } = null!;

    [MaxLength(2)]
    [RegularExpression(@"^[A-Za-z]{2}$", ErrorMessage = "Код ISO 3166-1 alpha-2")]
    public string? Country { get; set; }
}

public record CreateDriverRequest(
    [Required] string SteamId,
    [Required] string NickName,
    string? AvatarUrl
);