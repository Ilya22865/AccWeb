using AuthService.Models;

namespace AuthService.Services
{
    // Контракт генерации JWT-токена для пользователя.
    public interface ITokenGenerator
    {
        // Формирует access-токен с данными пользователя.
        Task<string> GenerateTokenAsync(int id, string steamId, string nickName, UserRole role);
    }
}
