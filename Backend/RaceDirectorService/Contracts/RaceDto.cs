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

    public RaceStatus? Status { get; set; }
}
