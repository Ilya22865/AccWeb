using Shared.Domain;

namespace RaceDirectorService.Domain;

public enum RaceStatus
{
    Scheduled,
    InProgress,
    Finished,
    Cancelled,
}

/// <summary>
/// Гонка, которую можно создать и на которую затем заявляются команды.
/// </summary>
public class Race : BaseEntity
{
    public const int MaxNameLength = 80;
    public const int MaxTrackLength = 80;
    public const int MaxDescriptionLength = 500;
    public const int MaxLaps = 1000;

    public string Name { get; private set; } = null!;
    public string Track { get; private set; } = null!;
    public DateTime StartsAt { get; private set; }
    public int Laps { get; private set; }
    public string? Description { get; private set; }
    public RaceStatus Status { get; private set; } = RaceStatus.Scheduled;

    /// <summary>AuthService UserId создателя: только он (или админ) меняет гонку.</summary>
    public int CreatedByAuthUserId { get; private set; }

    public static Race Create(
        string name,
        string? track,
        DateTime startsAt,
        int laps,
        string? description,
        int createdByAuthUserId
    )
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new DomainException("Race name cannot be empty");
        if (createdByAuthUserId <= 0)
            throw new DomainException("Creator id must be positive");

        var race = new Race
        {
            Name = NormalizeName(name),
            Track = NormalizeTrack(track),
            StartsAt = NormalizeStartsAt(startsAt),
            Laps = NormalizeLaps(laps),
            Description = NormalizeDescription(description),
            CreatedByAuthUserId = createdByAuthUserId,
        };

        return race;
    }

    public void Update(
        string? name,
        string? track,
        DateTime? startsAt,
        int? laps,
        string? description,
        RaceStatus? status,
        int actorAuthUserId,
        bool isAdmin
    )
    {
        EnsureCanEdit(actorAuthUserId, isAdmin);

        if (name is not null)
            Name = NormalizeName(name);
        if (track is not null)
            Track = NormalizeTrack(track);
        if (startsAt is not null)
            StartsAt = NormalizeStartsAt(startsAt.Value);
        if (laps is not null)
            Laps = NormalizeLaps(laps.Value);
        if (description is not null)
            Description = NormalizeDescription(description);
        if (status is not null)
        {
            if (!Enum.IsDefined(status.Value))
                throw new DomainException("Unknown race status");
            Status = status.Value;
        }
    }

    public void EnsureCanEdit(int actorAuthUserId, bool isAdmin)
    {
        if (!isAdmin && CreatedByAuthUserId != actorAuthUserId)
            throw new ForbiddenException("Only the race creator or an admin can change this race");
    }

    private static string NormalizeName(string name)
    {
        var trimmed = name.Trim();
        if (trimmed.Length > MaxNameLength)
            throw new DomainException(
                $"Race name cannot be longer than {MaxNameLength} characters"
            );
        return trimmed;
    }

    private static string NormalizeTrack(string? track)
    {
        if (string.IsNullOrWhiteSpace(track))
            return "TBD";

        var trimmed = track.Trim();
        if (trimmed.Length > MaxTrackLength)
            throw new DomainException(
                $"Track cannot be longer than {MaxTrackLength} characters"
            );
        return trimmed;
    }

    private static DateTime NormalizeStartsAt(DateTime startsAt)
    {
        if (startsAt == default)
            throw new DomainException("Race start time is required");

        return startsAt.Kind switch
        {
            DateTimeKind.Utc => startsAt,
            DateTimeKind.Local => startsAt.ToUniversalTime(),
            _ => DateTime.SpecifyKind(startsAt, DateTimeKind.Utc),
        };
    }

    private static int NormalizeLaps(int laps)
    {
        if (laps is < 0 or > MaxLaps)
            throw new DomainException($"Laps must be between 0 and {MaxLaps}");
        return laps;
    }

    private static string? NormalizeDescription(string? description)
    {
        if (string.IsNullOrWhiteSpace(description))
            return null;

        var trimmed = description.Trim();
        if (trimmed.Length > MaxDescriptionLength)
            throw new DomainException(
                $"Description cannot be longer than {MaxDescriptionLength} characters"
            );
        return trimmed;
    }
}
