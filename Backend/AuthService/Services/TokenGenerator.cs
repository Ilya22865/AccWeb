using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using AuthService.Models;
using Shared.Auth;

namespace AuthService.Services
{
    // Генерирует JWT-токен с claims пользователя и настройками из конфигурации.
    public class TokenGenerator : ITokenGenerator
    {
        private readonly IConfiguration _configuration;

        public TokenGenerator(IConfiguration configuration)
        {
            _configuration = configuration;
        }

        // Формирует подписанный JWT с идентификатором, SteamID, ником и ролью.
        public async Task<string> GenerateTokenAsync(
            int id,
            string steamId,
            string nickName,
            UserRole role
        )
        {
            var jwtSettings = _configuration.GetSection("JwtSettings");
            // RS256, если задан приватный ключ; иначе HS256 для локальной разработки.
            var credentials = JwtKeys.CreateSigningCredentials(_configuration);

            var claims = new[]
            {
                new Claim(ClaimTypes.NameIdentifier, id.ToString()),
                new Claim("steam_id", steamId),
                new Claim(ClaimTypes.Name, nickName),
                new Claim(ClaimTypes.Role, role.ToString()),
            };

            var token = new JwtSecurityToken(
                issuer: jwtSettings["Issuer"],
                audience: jwtSettings["Audience"],
                claims: claims,
                expires: DateTime.UtcNow.AddMinutes(2),
                signingCredentials: credentials
            );

            return new JwtSecurityTokenHandler().WriteToken(token);
        }
    }
}
