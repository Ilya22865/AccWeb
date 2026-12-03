using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace AuthService.Models;

/// Сообщение в outbox: будет опубликовано в Kafka фоновым воркером.
/// Пишется в той же транзакции, что и бизнес-данные (User и т.п.).
public class OutboxMessage
{
    public int Id { get; set; }

    // Имя топика Kafka
    [Required]
    [MaxLength(200)]
    public string Topic { get; set; } = null!;

    [Required]
    public string Payload { get; set; } = null!;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public DateTime? PublishedAt { get; set; }

    public int AttemptCount { get; set; } = 0;

    [MaxLength(1000)]
    public string? LastError { get; set; }

    /// <summary>Сообщение исчерпало попытки и больше не публикуется (DLQ-эквивалент).</summary>
    public DateTime? DeadLetteredAt { get; set; }
}
