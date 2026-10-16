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
    public class User
    {
        public int Id { get; set; }
        public string SteamId { get; set; } = null!;
        public string NickName { get; set; } = null!;
        public string? AvatarUrl { get; set; }
        public string? Email { get; set; }
        public UserRole Role { get; set; }
    }
}
