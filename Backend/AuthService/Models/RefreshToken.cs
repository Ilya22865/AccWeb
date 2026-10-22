using Shared.Domain;

namespace AuthService.Models
{
    // Refresh-токен пользователя: значение, срок действия и признак отзыва.
    public class RefreshToken : BaseEntity
    {
        public int UserId { get; set; }
        public User User { get; set; } = null!;
        public string Token { get; set; } = null!;
        public DateTime Expires { get; set; }

        // Отзыв — только через Revoke(), обратной операции нет.
        public bool IsRevoked { get; private set; }

        public void Revoke()
        {
            IsRevoked = true;
        }
    }
}
