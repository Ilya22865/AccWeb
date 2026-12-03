using Shared.Domain;

namespace AuthService.Models
{
    // Refresh-токен (сессия) пользователя. Само значение в БД не хранится — только SHA-256.
    public class RefreshToken : BaseEntity
    {
        public int UserId { get; set; }
        public User User { get; set; } = null!;

        // SHA-256 (hex) от значения токена, которое получил клиент.
        public string TokenHash { get; set; } = null!;

        // Все токены одной цепочки ротации (одной сессии) делят FamilyId.
        public Guid FamilyId { get; set; }

        public DateTime Expires { get; set; }

        // Отзыв — только через Revoke(), обратной операции нет.
        public bool IsRevoked { get; private set; }

        // Токен отозван потому, что его заменили новым. Повторное предъявление такого
        // токена означает кражу или гонку — вся цепочка (FamilyId) отзывается.
        public bool IsRotated { get; private set; }

        public DateTime? RevokedAt { get; private set; }

        public void Revoke(bool rotated = false)
        {
            if (IsRevoked)
                return;
            IsRevoked = true;
            IsRotated = rotated;
            RevokedAt = DateTime.UtcNow;
        }
    }
}
