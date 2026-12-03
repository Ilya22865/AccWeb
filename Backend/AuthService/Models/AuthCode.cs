using Shared.Domain;

namespace AuthService.Models;

/// <summary>
/// Одноразовый код, который Steam-callback отдаёт фронтенду вместо токенов.
/// Фронтенд меняет его на токены через POST /api/auth/steam/exchange.
/// В БД хранится только хеш.
/// </summary>
public class AuthCode : BaseEntity
{
    public string CodeHash { get; set; } = null!;
    public int UserId { get; set; }
    public DateTime ExpiresAt { get; set; }
    public DateTime? UsedAt { get; set; }
}
