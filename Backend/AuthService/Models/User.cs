using Shared.Domain;

namespace AuthService.Models
{
    // Роль пользователя в системе.
    public enum UserRole
    {
        // Явные значения: User = 0 — безопасный дефолт (default(UserRole) не должен быть Admin).
        User = 0,
        Admin = 1,
    }

    // Пользователь, прошедший вход через Steam OpenID.
    public class User : BaseEntity
    {
        public string SteamId { get; set; } = null!;
        public string NickName { get; set; } = null!;
        public string? AvatarUrl { get; set; }
        public string? Email { get; set; }

        // Роль меняется только повышением до Admin (из Admin:SteamIds в конфиге).
        public UserRole Role { get; private set; }

        public void ElevateToAdmin()
        {
            Role = UserRole.Admin;
        }
    }
}
