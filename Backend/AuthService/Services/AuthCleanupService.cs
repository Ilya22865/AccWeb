using AuthService.Data;
using Microsoft.EntityFrameworkCore;

namespace AuthService.Services;

/// <summary>Раз в час удаляет старые одноразовые коды и давно истёкшие refresh-токены.</summary>
public class AuthCleanupService(IServiceScopeFactory scopeFactory, ILogger<AuthCleanupService> logger)
    : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                using var scope = scopeFactory.CreateScope();
                var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

                var now = DateTime.UtcNow;
                var codes = await db
                    .AuthCodes.Where(c => c.ExpiresAt < now.AddHours(-1))
                    .ExecuteDeleteAsync(stoppingToken);
                // Хвост в 7 дней оставляем: по нему ловим повторное использование старых токенов.
                var tokens = await db
                    .RefreshTokens.Where(t => t.Expires < now.AddDays(-7))
                    .ExecuteDeleteAsync(stoppingToken);

                if (codes + tokens > 0)
                    logger.LogInformation("Очистка: кодов {Codes}, токенов {Tokens}", codes, tokens);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Ошибка очистки токенов");
            }

            try
            {
                await Task.Delay(TimeSpan.FromHours(1), stoppingToken);
            }
            catch (OperationCanceledException)
            {
                break;
            }
        }
    }
}
