namespace Shared.Domain;

public abstract class BaseEntity
{
    public int Id { get; set; }

    // Ставится один раз при создании; изменить после нельзя.
    public DateTime CreatedAt { get; init; } = DateTime.UtcNow;

    // Обновляется контекстом при каждом SaveChanges (см. ApplyTimestamps).
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}