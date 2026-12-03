namespace Shared.Events;

// Событие Kafka о регистрации нового пользователя в Auth-сервисе.
public record UserRegisteredEvent(
    int AuthUserId,
    string SteamId,
    string NickName,
    string? AvatarUrl,
    string? Email,
    int SchemaVersion = 1
);
