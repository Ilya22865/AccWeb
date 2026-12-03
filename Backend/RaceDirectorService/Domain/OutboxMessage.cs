namespace RaceDirectorService.Domain;

/// <summary>
/// Сообщение для Kafka. Пишется в той же транзакции, что и изменение гонки,
/// публикуется фоновым OutboxPublisher.
/// </summary>
public class OutboxMessage
{
    public int Id { get; set; }
    public string Topic { get; set; } = null!;
    public string Payload { get; set; } = null!;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? PublishedAt { get; set; }
    public int AttemptCount { get; set; }
    public string? LastError { get; set; }

    /// <summary>Сообщение исчерпало попытки и больше не публикуется (DLQ-эквивалент).</summary>
    public DateTime? DeadLetteredAt { get; set; }
}
