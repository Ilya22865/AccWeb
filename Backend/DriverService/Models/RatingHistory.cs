namespace DriverService.Models;

public class RatingHistory
{
    public int Id { get; set; }
    public int RaceId { get; set; }
    public int Position { get; set; }
    public int OldRating { get; set; }
    public int NewRating { get; set; }
    public int RatingDelta { get; set; }
    public DateTime CreatedAt { get; set; }

    public int DriverId { get; set; }
}
