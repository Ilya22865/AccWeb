using Shared.Domain;

namespace DriverService.Modules.Notifications;

// Значения хранятся числами — порядок менять нельзя, новые только в конец.
public enum NotificationType
{
    InvitationReceived = 0,
    InvitationAccepted = 1,
    InvitationRejected = 2,
    EntryConfirmed = 3,
    RaceFinished = 4,
    RaceCancelled = 5,
}

/// <summary>Уведомление пилоту внутри приложения. Пишется в той же транзакции, что и событие.</summary>
public class Notification : BaseEntity
{
    public const int MaxTitleLength = 120;
    public const int MaxBodyLength = 500;

    public int DriverId { get; private set; }
    public NotificationType Type { get; private set; }
    public string Title { get; private set; } = null!;
    public string? Body { get; private set; }

    // Ссылки для перехода на фронтенде (что именно произошло).
    public int? TeamId { get; private set; }
    public int? RaceId { get; private set; }

    public DateTime? ReadAt { get; private set; }

    public static Notification Create(
        int driverId,
        NotificationType type,
        string title,
        string? body = null,
        int? teamId = null,
        int? raceId = null
    )
    {
        if (driverId <= 0)
            throw new DomainException("Driver id must be positive");
        if (string.IsNullOrWhiteSpace(title))
            throw new DomainException("Notification title cannot be empty");

        return new Notification
        {
            DriverId = driverId,
            Type = type,
            Title = Trim(title, MaxTitleLength),
            Body = string.IsNullOrWhiteSpace(body) ? null : Trim(body, MaxBodyLength),
            TeamId = teamId,
            RaceId = raceId,
        };
    }

    public void MarkRead()
    {
        ReadAt ??= DateTime.UtcNow;
    }

    private static string Trim(string value, int max)
    {
        var v = value.Trim();
        return v.Length <= max ? v : v[..max];
    }
}

public record NotificationResponse(
    int Id,
    NotificationType Type,
    string Title,
    string? Body,
    int? TeamId,
    int? RaceId,
    bool IsRead,
    DateTime CreatedAt
);
