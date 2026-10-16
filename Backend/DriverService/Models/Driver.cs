using System.ComponentModel.DataAnnotations.Schema;

namespace DriverService.Models;

// Ранг (уровень) пилота, вычисляемый по рейтингу и числу гонок.
public enum DriverRank
{
    Rookie,
    Iron,
    Bronze,
    Silver,
    Gold,
}

// Сущность пилота: учётные привязки, профиль и статистика гонок.
public class Driver
{
    public const int DefaultRating = 500;
    public const int RookieRacesThreshold = 10;

    public int Id { get; set; }
    public int AuthUserId { get; set; }
    public string SteamId { get; set; } = null!;
    public string NickName { get; set; } = null!;

    /// <summary>Реальное имя (Имя Фамилия). Вводит пользователь, Steam его не знает.</summary>
    public string? FullName { get; set; }
    public string? Country { get; set; }
    public string? AvatarUrl { get; set; }
    public int Rating { get; set; } = DefaultRating;

    [NotMapped]
    public DriverRank Rank => CalculateRank(Rating, RacesCount);
    public int RacesCount { get; set; }
    public int WinsCount { get; set; }
    public int TopTenCount { get; set; }
    public int PodiumsCount { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    // Вычисляет ранг пилота по рейтингу с учётом порога числа гонок.
    private static DriverRank CalculateRank(int rating, int racesCount)
    {
        if (racesCount < RookieRacesThreshold)
            return DriverRank.Rookie;
        return rating switch
        {
            >= 3000 => DriverRank.Gold,
            >= 1500 => DriverRank.Silver,
            >= 500 => DriverRank.Bronze,
            _ => DriverRank.Iron,
        };
    }
}
