using System.ComponentModel.DataAnnotations.Schema;
using DriverService.Modules.Teams.Domain;
using Shared.Domain;

namespace DriverService.Modules.Drivers.Domain;

public enum DriverRank
{
    Rookie,
    Iron,
    Bronze,
    Silver,
    Gold,
}

public class Driver : BaseEntity
{
    public const int DefaultRating = 500;
    public const int RookieRacesThreshold = 10;

    public int AuthUserId { get; private set; }
    public string SteamId { get; private set; } = null!;
    public string NickName { get; set; } = null!;
    public List<TeamMember> TeamMemberships { get; set; } = new();
    public List<Team> OwnedTeams { get; set; } = new();
    public string? FullName { get; set; }
    public string? Country { get; set; }
    public string? AvatarUrl { get; set; }
    public int Rating { get; set; } = DefaultRating;

    public List<RatingHistory> RatingHistory { get; set; } = new();

    [NotMapped]
    public DriverRank Rank => CalculateRank(Rating, RacesCount);
    public int RacesCount { get; set; }
    public int WinsCount { get; set; }
    public int TopTenCount { get; set; }
    public int PodiumsCount { get; set; }

    // Единственный способ задать AuthUserId/SteamId — создать водителя.
    public static Driver Create(int authUserId, string steamId, string nickName, string? avatarUrl)
    {
        return new Driver
        {
            AuthUserId = authUserId,
            SteamId = steamId,
            NickName = nickName,
            AvatarUrl = avatarUrl,
        };
    }

    /// <summary>
    /// Обновляет данные, источником истины для которых является Steam.
    /// Нужно и для обычного user.updated, и для «дозаполнения» заглушки,
    /// созданной событием race.finished, пришедшим раньше user.registered.
    /// </summary>
    public void ApplySteamProfile(string steamId, string nickName, string? avatarUrl)
    {
        SteamId = steamId;
        NickName = nickName;
        AvatarUrl = avatarUrl;
    }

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
