using DriverService.Modules.Drivers.Domain;
using Shared.Domain;

namespace DriverService.Modules.Teams.Domain;

/// <summary>
/// Пилот в экипаже машины. RaceId денормализован, чтобы один пилот
/// не мог оказаться в двух машинах одной гонки.
/// </summary>
public class TeamEntryDriver : BaseEntity
{
    public int TeamEntryId { get; private set; }
    public int RaceId { get; private set; }
    public int DriverId { get; private set; }

    public TeamEntry TeamEntry { get; private set; } = null!;
    public Driver Driver { get; private set; } = null!;

    internal static TeamEntryDriver Create(TeamEntry entry, int driverId)
    {
        return new TeamEntryDriver
        {
            TeamEntry = entry,
            TeamEntryId = entry.Id,
            RaceId = entry.RaceId,
            DriverId = driverId,
        };
    }
}
