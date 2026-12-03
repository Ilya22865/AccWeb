using Shared.Domain;

namespace RaceDirectorService.Domain;

/// <summary>
/// Значения заданы явно: в БД статус хранится числом, порядок менять нельзя.
/// Scheduled — регистрация открыта; RegistrationClosed — заявки закрыты, ждём старта.
/// </summary>
public enum RaceStatus
{
    Scheduled = 0,
    InProgress = 1,
    Finished = 2,
    Cancelled = 3,
    RegistrationClosed = 4,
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
        int actorAuthUserId,
        bool isAdmin
    )
    {
        EnsureCanEdit(actorAuthUserId, isAdmin);
        if (Status is not (RaceStatus.Scheduled or RaceStatus.RegistrationClosed))
            throw new ConflictException($"Race cannot be edited in status {Status}");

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
    }

    public bool IsRegistrationOpen => Status == RaceStatus.Scheduled;

    private readonly List<RaceResult> _results = new();
    public IReadOnlyList<RaceResult> Results => _results;

    public void CloseRegistration(int actorAuthUserId, bool isAdmin)
    {
        EnsureCanEdit(actorAuthUserId, isAdmin);
        EnsureStatus(RaceStatus.Scheduled, "close registration");
        Status = RaceStatus.RegistrationClosed;
    }

    public void OpenRegistration(int actorAuthUserId, bool isAdmin)
    {
        EnsureCanEdit(actorAuthUserId, isAdmin);
        EnsureStatus(RaceStatus.RegistrationClosed, "open registration");
        Status = RaceStatus.Scheduled;
    }

    public void Start(int actorAuthUserId, bool isAdmin)
    {
        EnsureCanEdit(actorAuthUserId, isAdmin);
        EnsureStatus(RaceStatus.Scheduled, "start", RaceStatus.RegistrationClosed);
        Status = RaceStatus.InProgress;
    }

    public void Cancel(int actorAuthUserId, bool isAdmin)
    {
        EnsureCanEdit(actorAuthUserId, isAdmin);
        EnsureStatus(
            RaceStatus.Scheduled,
            "cancel",
            RaceStatus.RegistrationClosed,
            RaceStatus.InProgress
        );
        Status = RaceStatus.Cancelled;
    }

    /// <summary>
    /// Завершает гонку и фиксирует результаты. Позиции должны идти подряд с 1 без пропусков,
    /// пилот может встречаться только один раз.
    /// </summary>
    public void Finish(
        IReadOnlyCollection<RaceResult> results,
        int actorAuthUserId,
        bool isAdmin
    )
    {
        EnsureCanEdit(actorAuthUserId, isAdmin);
        EnsureStatus(RaceStatus.InProgress, "finish");

        if (results.Count == 0)
            throw new DomainException("Race results cannot be empty");
        if (results.Select(r => r.AuthUserId).Distinct().Count() != results.Count)
            throw new DomainException("A driver can appear in the results only once");

        var positions = results.Select(r => r.Position).OrderBy(p => p).ToArray();
        for (var i = 0; i < positions.Length; i++)
        {
            if (positions[i] != i + 1)
                throw new DomainException("Positions must be unique and go 1..N without gaps");
        }

        _results.AddRange(results);
        Status = RaceStatus.Finished;
    }

    public void EnsureCanDelete(int actorAuthUserId, bool isAdmin)
    {
        EnsureCanEdit(actorAuthUserId, isAdmin);
        if (Status is RaceStatus.InProgress or RaceStatus.Finished)
            throw new ConflictException($"Race in status {Status} cannot be deleted");
    }

    private void EnsureStatus(RaceStatus expected, string action, params RaceStatus[] alsoAllowed)
    {
        if (Status != expected && !alsoAllowed.Contains(Status))
            throw new ConflictException($"Cannot {action}: race is {Status}");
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

        var utc = startsAt.Kind switch
        {
            DateTimeKind.Utc => startsAt,
            DateTimeKind.Local => startsAt.ToUniversalTime(),
            _ => DateTime.SpecifyKind(startsAt, DateTimeKind.Utc),
        };

        // Гонку нельзя создать/перенести в прошлое: иначе заявки и старт теряют смысл.
        if (utc <= DateTime.UtcNow)
            throw new DomainException("Race start time must be in the future");

        return utc;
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
