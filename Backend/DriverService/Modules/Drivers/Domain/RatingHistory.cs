using Shared.Domain;

namespace DriverService.Modules.Drivers.Domain;

public class RatingHistory : BaseEntity
{
    public int RaceId { get; set; }
    public int Position { get; set; }
    public int OldRating { get; set; }
    public int NewRating { get; set; }
    public int RatingDelta { get; set; }

    public int DriverId { get; set; }
}
