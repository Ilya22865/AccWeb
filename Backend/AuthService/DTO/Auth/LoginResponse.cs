using AuthService.Models;

namespace AuthService.DTO.Auth
{
    // Ответ на успешный вход: токены и данные пользователя.
    public record LoginResponse(
        string Token,
        string RefreshToken,
        int UserId,
        string NickName,
        string? AvatarUrl,
        UserRole Role
    );
}
