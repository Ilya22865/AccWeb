using System.ComponentModel.DataAnnotations;
using RaceDirectorService.Domain;

namespace RaceDirectorService.Contracts;

public record RaceResponse(
    int Id,
    string Name,
    string Track,
    DateTime StartsAt,
    int Laps,
    string? Description,
    RaceStatus Status,
    int CreatedByAuthUserId,
    DateTime CreatedAt
);

public class CreateRaceRequest
{
    [Required]
    [MaxLength(Race.MaxNameLength)]
    public string Name { get; set; } = null!;

    [MaxLength(Race.MaxTrackLength)]
    public string? Track { get; set; }

    [Required]
    public DateTime? StartsAt { get; set; }

    [Range(0, Race.MaxLaps)]
    public int Laps { get; set; }

    [MaxLength(Race.MaxDescriptionLength)]
    public string? Description { get; set; }
}

public class UpdateRaceRequest
{
    [MaxLength(Race.MaxNameLength)]
    public string? Name { get; set; }

    [MaxLength(Race.MaxTrackLength)]
    public string? Track { get; set; }

    public DateTime? StartsAt { get; set; }

    [Range(0, Race.MaxLaps)]
    public int? Laps { get; set; }

    [MaxLength(Race.MaxDescriptionLength)]
    public string? Description { get; set; }
}

public class RaceResultItem
{
    [Range(1, int.MaxValue)]
    public int AuthUserId { get; set; }

    [Range(1, int.MaxValue)]
    public int TeamId { get; set; }

    [Range(1, int.MaxValue)]
    public int Position { get; set; }

    [Range(1, int.MaxValue)]
    public int? BestLapMs { get; set; }
}

public class FinishRaceRequest
{
    [Required]
    [MinLength(1)]
    public List<RaceResultItem> Results { get; set; } = new();
}

public record RaceResultResponse(
    int AuthUserId,
    int TeamId,
    int Position,
    int? BestLapMs
);
