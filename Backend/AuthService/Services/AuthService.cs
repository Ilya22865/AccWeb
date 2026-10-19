using System.Security.Cryptography;
using AuthService.Data;
using AuthService.DTO.Auth;
using AuthService.Models;
using Microsoft.EntityFrameworkCore;
using Shared.Events;

namespace AuthService.Services;

// Основная логика аутентификации: вход через Steam, выдача токенов и обновление сессии.
public class AuthService : IAuthService
{
    private readonly AppDbContext _context;
    private readonly ITokenGenerator _tokenGenerator;
    private readonly IEventPublisher _eventPublisher;
    private readonly IConfiguration _configuration;

    public AuthService(
        AppDbContext context,
        ITokenGenerator tokenGenerator,
        IEventPublisher eventPublisher,
        IConfiguration configuration
    )
    {
        _context = context;
        _tokenGenerator = tokenGenerator;
        _eventPublisher = eventPublisher;
        _configuration = configuration;
    }

    // Проверяет refresh-токен из БД: существует, не отозван и не истёк.
    private async Task<RefreshToken> ValidateRefreshTokenAsync(string refreshTokenStr)
    {
        if (string.IsNullOrEmpty(refreshTokenStr))
            throw new Exception("Refresh token is required");

        var refreshToken =
            await _context.RefreshTokens.FirstOrDefaultAsync(t => t.Token == refreshTokenStr)
            ?? throw new Exception("Invalid refresh token");

        if (refreshToken.IsRevoked)
            throw new Exception("Refresh token revoked");

        if (refreshToken.Expires < DateTime.UtcNow)
            throw new Exception("Refresh token expired");

        return refreshToken;
    }

    // Обновляет пару токенов: отзывает старый refresh-токен и выдаёт новый.
    public async Task<RefreshTokenResponse> RefreshAsync(RefreshTokenRequest request)
    {
        var refreshToken = await ValidateRefreshTokenAsync(request.RefreshToken);

        var user =
            await _context.Users.FindAsync(refreshToken.UserId)
            ?? throw new Exception("User not found");

        var accessToken = await _tokenGenerator.GenerateTokenAsync(
            user.Id,
            user.SteamId,
            user.NickName,
            user.Role
        );
        var newRefreshTokenStr = GenerateRefreshToken();

        refreshToken.IsRevoked = true;

        _context.RefreshTokens.Add(
            new RefreshToken
            {
                Token = newRefreshTokenStr,
                UserId = user.Id,
                Expires = DateTime.UtcNow.AddDays(30),
                CreatedAt = DateTime.UtcNow,
            }
        );
        await _context.SaveChangesAsync();

        return new RefreshTokenResponse(accessToken, newRefreshTokenStr);
    }

    // Вход/регистрация через Steam: создаёт или обновляет пользователя и возвращает токены.
    public async Task<LoginResponse> LoginWithSteamAsync(SteamProfile profile)
    {
        var user = await _context.Users.FirstOrDefaultAsync(u => u.SteamId == profile.SteamId);
        var isNew = user is null;
        var steamDataChanged = false;

        if (user is null)
        {
            // Первый вход через Steam = регистрация.
            user = new User
            {
                SteamId = profile.SteamId,
                NickName = profile.NickName,
                AvatarUrl = profile.AvatarUrl,
                Role = IsConfiguredAdmin(profile.SteamId) ? UserRole.Admin : UserRole.User,
            };
            _context.Users.Add(user);
        }
        else
        {
            // Steam — источник истины для ника/аватара (локально они не редактируются),
            // поэтому синхронизируем их при каждом входе. FullName живёт в DriverService
            // и здесь не трогается.
            steamDataChanged =
                user.NickName != profile.NickName || user.AvatarUrl != profile.AvatarUrl;
            if (steamDataChanged)
            {
                user.NickName = profile.NickName;
                user.AvatarUrl = profile.AvatarUrl;
            }

            // Конфиг повышает до Admin, но не понижает: ручные роли не затираются.
            var elevated = IsConfiguredAdmin(user.SteamId) && user.Role != UserRole.Admin;
            if (elevated)
                user.Role = UserRole.Admin;
        }

        // Токены и события готовим в памяти, затем один SaveChanges — всё в одной транзакции.
        var token = await _tokenGenerator.GenerateTokenAsync(
            user.Id,
            user.SteamId,
            user.NickName,
            user.Role
        );

        var refreshTokenStr = GenerateRefreshToken();
        _context.RefreshTokens.Add(
            new RefreshToken
            {
                Token = refreshTokenStr,
                UserId = user.Id,
                Expires = DateTime.UtcNow.AddDays(30),
                CreatedAt = DateTime.UtcNow,
            }
        );

        if (isNew)
        {
            await _eventPublisher.PublishUserRegisteredAsync(
                new UserRegisteredEvent(
                    user.Id,
                    user.SteamId,
                    user.NickName,
                    user.AvatarUrl,
                    user.Email
                )
            );
        }
        else if (steamDataChanged)
        {
            await _eventPublisher.PublishUserUpdatedAsync(
                new UserUpdatedEvent(user.Id, user.SteamId, user.NickName, user.AvatarUrl)
            );
        }

        // Один коммит: User (+RefreshToken) + OutboxMessage — всё атомарно.
        await _context.SaveChangesAsync();

        return new LoginResponse(
            token,
            refreshTokenStr,
            user.Id,
            user.NickName,
            user.AvatarUrl,
            user.Role
        );
    }

    /// <summary>SteamId (из Admin:SteamIds, через запятую) должен получить роль Admin.</summary>
    private bool IsConfiguredAdmin(string steamId)
    {
        var raw = _configuration["Admin:SteamIds"];
        if (string.IsNullOrWhiteSpace(raw))
            return false;

        return raw.Split(
                ',',
                StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries
            )
            .Contains(steamId);
    }

    // Генерирует случайный refresh-токен.
    private static string GenerateRefreshToken()
    {
        return Convert.ToBase64String(RandomNumberGenerator.GetBytes(64));
    }
}
