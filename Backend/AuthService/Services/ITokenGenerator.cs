using AuthService.Models;

namespace AuthService.Services
{
    public interface ITokenGenerator
    {
        Task<string> GenerateTokenAsync(int id, string steamId, string nickName, UserRole role);
    }
}
