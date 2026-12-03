using Shared.Domain;

namespace RaceDirectorService.Domain;

/// <summary>Результат одного пилота в завершённой гонке.</summary>
public class RaceResult : BaseEntity
{
    public int RaceId { get; private set; }

    /// <summary>AuthService UserId пилота (так же идентифицируется пилот в DriverService).</summary>
    public int AuthUserId { get; private set; }

    public int TeamId { get; private set; }
    public int Position { get; private set; }

    /// <summary>Лучший круг в миллисекундах, если известен.</summary>
    public int? BestLapMs { get; private set; }

    public static RaceResult Create(int authUserId, int teamId, int position, int? bestLapMs)
    {
        if (authUserId <= 0)
            throw new DomainException("Driver id must be positive");
        if (teamId <= 0)
            throw new DomainException("Team id must be positive");
        if (position <= 0)
            throw new DomainException("Position must be positive");
        if (bestLapMs is <= 0)
            throw new DomainException("Best lap must be positive");

        return new RaceResult
        {
            AuthUserId = authUserId,
            TeamId = teamId,
            Position = position,
            BestLapMs = bestLapMs,
        };
    }
}
