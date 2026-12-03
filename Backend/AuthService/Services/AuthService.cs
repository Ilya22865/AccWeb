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
        IConfiguration configuration,
        ILogger<AuthService> logger
    )
    {
        _logger = logger;
        _context = context;
        _tokenGenerator = tokenGenerator;
        _eventPublisher = eventPublisher;
        _configuration = configuration;
    }

    private static readonly TimeSpan CodeLifetime = TimeSpan.FromSeconds(60);
    private static readonly TimeSpan RefreshLifetime = TimeSpan.FromDays(30);

    private readonly ILogger<AuthService> _logger;

    // Создаёт refresh-токен: клиенту уходит значение, в БД — только хеш.
    private (string Raw, RefreshToken Entity) NewRefreshToken(int userId, Guid familyId)
    {
        var raw = TokenSecrets.Generate(64);
        var entity = new RefreshToken
        {
            UserId = userId,
            TokenHash = TokenSecrets.Hash(raw),
            FamilyId = familyId,
            Expires = DateTime.UtcNow + RefreshLifetime,
        };
        return (raw, entity);
    }

    // Обновляет пару токенов. Старый токен отзывается как «заменённый»; если его предъявят
    // повторно — это reuse: отзываем всю цепочку (сессию), пользователю придётся войти заново.
    public async Task<RefreshTokenResponse> RefreshAsync(RefreshTokenRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.RefreshToken))
            throw new AuthException("Refresh token is required");

        var hash = TokenSecrets.Hash(request.RefreshToken);
        var token =
            await _context.RefreshTokens.FirstOrDefaultAsync(t => t.TokenHash == hash)
            ?? throw new AuthException("Invalid refresh token");

        if (token.IsRevoked)
        {
            if (token.IsRotated)
            {
                var family = await _context
                    .RefreshTokens.Where(t => t.FamilyId == token.FamilyId && !t.IsRevoked)
                    .ToListAsync();
                foreach (var t in family)
                    t.Revoke();
                await _context.SaveChangesAsync();

                _logger.LogWarning(
                    "Повторное использование refresh-токена: сессия {FamilyId} пользователя {UserId} отозвана",
                    token.FamilyId,
                    token.UserId
                );
            }
            throw new AuthException("Refresh token revoked");
        }

        if (token.Expires < DateTime.UtcNow)
            throw new AuthException("Refresh token expired");

        var user =
            await _context.Users.FindAsync(token.UserId)
            ?? throw new AuthException("User not found");

        // Атомарно «забираем» токен: если параллельный запрос успел раньше, затронуто 0 строк.
        var now = DateTime.UtcNow;
        var claimed = await _context
            .RefreshTokens.Where(t => t.Id == token.Id && !t.IsRevoked)
            .ExecuteUpdateAsync(set =>
                set.SetProperty(t => t.IsRevoked, true)
                    .SetProperty(t => t.IsRotated, true)
                    .SetProperty(t => t.RevokedAt, now)
                    .SetProperty(t => t.UpdatedAt, now)
            );
        if (claimed == 0)
            throw new AuthException("Refresh token has already been used");

        var accessToken = await _tokenGenerator.GenerateTokenAsync(
            user.Id,
            user.SteamId,
            user.NickName,
            user.Role
        );
        var (raw, entity) = NewRefreshToken(user.Id, token.FamilyId);
        _context.RefreshTokens.Add(entity);
        await _context.SaveChangesAsync();

        return new RefreshTokenResponse(accessToken, raw);
    }

    // Выход: отзывает токен текущей сессии. Неизвестный токен не раскрываем — просто выходим.
    public async Task LogoutAsync(string refreshToken)
    {
        if (string.IsNullOrWhiteSpace(refreshToken))
            return;

        var hash = TokenSecrets.Hash(refreshToken);
        var token = await _context.RefreshTokens.FirstOrDefaultAsync(t => t.TokenHash == hash);
        if (token is null || token.IsRevoked)
            return;

        var family = await _context
            .RefreshTokens.Where(t => t.FamilyId == token.FamilyId && !t.IsRevoked)
            .ToListAsync();
        foreach (var t in family)
            t.Revoke();
        await _context.SaveChangesAsync();
    }

    public async Task LogoutAllAsync(int userId)
    {
        var tokens = await _context
            .RefreshTokens.Where(t => t.UserId == userId && !t.IsRevoked)
            .ToListAsync();
        foreach (var t in tokens)
            t.Revoke();
        await _context.SaveChangesAsync();
    }

    // Меняет одноразовый код на сессию. Код действует 60 секунд и только один раз.
    public async Task<LoginResponse> ExchangeCodeAsync(string code)
    {
        if (string.IsNullOrWhiteSpace(code))
            throw new AuthException("Code is required");

        var hash = TokenSecrets.Hash(code);
        var authCode =
            await _context.AuthCodes.FirstOrDefaultAsync(c => c.CodeHash == hash)
            ?? throw new AuthException("Invalid code");

        var now = DateTime.UtcNow;
        if (authCode.UsedAt is not null || authCode.ExpiresAt <= now)
            throw new AuthException("Code has expired or has already been used");

        var claimed = await _context
            .AuthCodes.Where(c => c.Id == authCode.Id && c.UsedAt == null)
            .ExecuteUpdateAsync(set =>
                set.SetProperty(c => c.UsedAt, now).SetProperty(c => c.UpdatedAt, now)
            );
        if (claimed == 0)
            throw new AuthException("Code has expired or has already been used");

        var user =
            await _context.Users.FindAsync(authCode.UserId)
            ?? throw new AuthException("User not found");

        var accessToken = await _tokenGenerator.GenerateTokenAsync(
            user.Id,
            user.SteamId,
            user.NickName,
            user.Role
        );
        var (raw, entity) = NewRefreshToken(user.Id, Guid.NewGuid());
        _context.RefreshTokens.Add(entity);
        await _context.SaveChangesAsync();

        return new LoginResponse(
            accessToken,
            raw,
            user.Id,
            user.NickName,
            user.AvatarUrl,
            user.Role
        );
    }

    // Вход/регистрация через Steam: создаёт или обновляет пользователя и выдаёт одноразовый код.
    public async Task<string> CreateSteamLoginCodeAsync(SteamProfile profile)
    {
        // Транзакция нужна, чтобы пользователь, событие в outbox и код сохранились атомарно,
        // но сначала мы должны получить настоящий Id нового пользователя: до SaveChanges
        // у него временное значение, и оно не должно попасть ни в событие, ни в токен.
        await using var tx = await _context.Database.BeginTransactionAsync();

        var user = await _context.Users.FirstOrDefaultAsync(u => u.SteamId == profile.SteamId);
        var isNew = user is null;
        var steamDataChanged = false;

        if (user is null)
        {
            user = new User
            {
                SteamId = profile.SteamId,
                NickName = profile.NickName,
                AvatarUrl = profile.AvatarUrl,
            };
            if (IsConfiguredAdmin(profile.SteamId))
                user.ElevateToAdmin();
            _context.Users.Add(user);
            await _context.SaveChangesAsync(); // user.Id теперь настоящий
        }
        else
        {
            // Steam — источник истины для ника/аватара (локально они не редактируются),
            // поэтому синхронизируем их при каждом входе. FullName живёт в DriverService.
            steamDataChanged =
                user.NickName != profile.NickName || user.AvatarUrl != profile.AvatarUrl;
            if (steamDataChanged)
            {
                user.NickName = profile.NickName;
                user.AvatarUrl = profile.AvatarUrl;
            }

            // Конфиг повышает до Admin, но не понижает: ручные роли не затираются.
            if (IsConfiguredAdmin(user.SteamId) && user.Role != UserRole.Admin)
                user.ElevateToAdmin();
        }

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

        var code = TokenSecrets.Generate(32);
        _context.AuthCodes.Add(
            new AuthCode
            {
                CodeHash = TokenSecrets.Hash(code),
                UserId = user.Id,
                ExpiresAt = DateTime.UtcNow + CodeLifetime,
            }
        );

        await _context.SaveChangesAsync();
        await tx.CommitAsync();
        return code;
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
}
