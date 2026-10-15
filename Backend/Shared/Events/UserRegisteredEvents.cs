namespace Shared.Events;

public record UserRegisteredEvent(
    int AuthUserId,
    string SteamId,
    string NickName,
    string? AvatarUrl,
    string? Email
);
