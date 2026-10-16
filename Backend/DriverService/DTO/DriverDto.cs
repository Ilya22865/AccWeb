using System.ComponentModel.DataAnnotations;
using DriverService.Models;

namespace DriverService.DTO
{
    // DTO ответа с данными профиля пилота, отдаваемый API.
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

    // DTO запроса на обновление профиля пилота (реальное имя и страна).
    public class UpdateProfileRequest
    {
        [Required]
        [RegularExpression(
            @"^[А-Яа-яA-Za-z]+\s[А-Яа-яA-Za-z]+$",
            ErrorMessage = "Имя и фамилия в формате 'Имя Фамилия'"
        )]
        public string FullName { get; set; } = null!;

        [MaxLength(2)]
        [RegularExpression(@"^[A-Za-z]{2}$", ErrorMessage = "Код ISO 3166-1 alpha-2")]
        public string? Country { get; set; }
    }
}
