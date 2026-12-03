namespace Shared.Events;

/// <summary>
/// Публикуется при входе пользователя, если его Steam-ник или аватар изменились.
/// FullName (реальное имя) сюда не попадает: он редактируется в DriverService.
/// </summary>
public record UserUpdatedEvent(
    int AuthUserId,
    string SteamId,
    string NickName,
    string? AvatarUrl,
    int SchemaVersion = 1
);
