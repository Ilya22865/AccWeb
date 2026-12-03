using DriverService.Modules.Drivers.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace DriverService.Modules.Notifications;

/// <summary>
/// Раз в сутки удаляет прочитанные уведомления старше 90 дней,
/// чтобы таблица не росла бесконечно.
/// </summary>
public class NotificationCleanupService(
    IServiceScopeFactory scopeFactory,
    ILogger<NotificationCleanupService> logger
) : BackgroundService
{
    private static readonly TimeSpan Retention = TimeSpan.FromDays(90);
    private static readonly TimeSpan Interval = TimeSpan.FromHours(24);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                using var scope = scopeFactory.CreateScope();
                var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
                var cutoff = DateTime.UtcNow - Retention;

                var deleted = await db
                    .Notifications.Where(n => n.ReadAt != null && n.ReadAt < cutoff)
                    .ExecuteDeleteAsync(stoppingToken);

                if (deleted > 0)
                    logger.LogInformation(
                        "Удалено {Count} прочитанных уведомлений старше {Days} дней",
                        deleted,
                        Retention.TotalDays
                    );
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Ошибка очистки уведомлений");
            }

            try
            {
                await Task.Delay(Interval, stoppingToken);
            }
            catch (OperationCanceledException)
            {
                break;
            }
        }
    }
}
