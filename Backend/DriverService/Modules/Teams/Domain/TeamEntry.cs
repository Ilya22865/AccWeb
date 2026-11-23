using Shared.Domain;

namespace DriverService.Modules.Teams.Domain;

/// <summary>
/// Заявка команды на конкретную гонку: одна «машина» с экипажем.
/// На одну гонку команда может заявить до двух машин.
/// </summary>
public class TeamEntry : BaseEntity
{
    public const int MinDrivers = 1;
    public const int MaxDrivers = 5;
    public const int MaxEntriesPerTeamPerRace = 2;
    public const int MaxNameLength = 40;
    public const int MaxCarNumberLength = 10;

    private readonly List<TeamEntryDriver> _drivers = new();
    public IReadOnlyCollection<TeamEntryDriver> Drivers => _drivers.AsReadOnly();

    public int TeamId { get; private set; }
    public int RaceId { get; private set; }
    public int Slot { get; private set; }
    public string Name { get; private set; } = null!;
    public string? CarNumber { get; private set; }

    public Team Team { get; private set; } = null!;

    public static TeamEntry Create(
        int teamId,
        int raceId,
        int slot,
        string? name,
        string? carNumber,
        IEnumerable<int> driverIds
    )
    {
        if (teamId <= 0)
            throw new DomainException("Team id must be positive");
        if (raceId <= 0)
            throw new DomainException("Race id must be positive");
        if (slot is < 1 or > MaxEntriesPerTeamPerRace)
            throw new DomainException($"Car slot must be between 1 and {MaxEntriesPerTeamPerRace}");

        var entry = new TeamEntry
        {
            TeamId = teamId,
            RaceId = raceId,
            Slot = slot,
            Name = string.IsNullOrWhiteSpace(name) ? $"Car #{slot}" : name.Trim(),
            CarNumber = NormalizeCarNumber(carNumber),
        };

        if (entry.Name.Length > MaxNameLength)
            throw new DomainException(
                $"Car name cannot be longer than {MaxNameLength} characters"
            );

        entry.SetDrivers(driverIds);
        return entry;
    }

    public void Rename(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new DomainException("Car name cannot be empty");

        var trimmed = name.Trim();
        if (trimmed.Length > MaxNameLength)
            throw new DomainException(
                $"Car name cannot be longer than {MaxNameLength} characters"
            );

        Name = trimmed;
    }

    public void ChangeCarNumber(string? carNumber)
    {
        CarNumber = NormalizeCarNumber(carNumber);
    }

    /// <summary>
    /// Полностью заменяет экипаж машины. Драйверы должны быть активными
    /// участниками команды — это проверяет сервис.
    /// </summary>
    public void SetDrivers(IEnumerable<int> driverIds)
    {
        var raw = driverIds.ToArray();
        if (raw.Any(id => id <= 0))
            throw new DomainException("Driver id must be positive");

        var ids = raw.Distinct().ToArray();
        if (raw.Length != ids.Length)
            throw new DomainException("Driver list contains duplicates");
        if (ids.Length is < MinDrivers or > MaxDrivers)
            throw new DomainException(
                $"A car must have between {MinDrivers} and {MaxDrivers} drivers"
            );

        var existing = _drivers.ToDictionary(d => d.DriverId);
        foreach (var removed in existing.Keys.Except(ids).ToList())
            _drivers.Remove(existing[removed]);
        foreach (var added in ids.Where(id => !existing.ContainsKey(id)))
            _drivers.Add(TeamEntryDriver.Create(this, added));
    }

    private static string? NormalizeCarNumber(string? carNumber)
    {
        if (string.IsNullOrWhiteSpace(carNumber))
            return null;

        var trimmed = carNumber.Trim();
        if (trimmed.Length > MaxCarNumberLength)
            throw new DomainException(
                $"Car number cannot be longer than {MaxCarNumberLength} characters"
            );

        return trimmed;
    }
}
