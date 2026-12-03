using System.Data.Common;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Shared.Observability;

/// <summary>Снимок состояния outbox для метрик и ops-эндпоинтов.</summary>
public sealed record OutboxStats(long Pending, long DeadLettered, double OldestPendingAgeSeconds);

/// <summary>Dead-letter сообщение, отдаваемое оператору через ops-эндпоинт.</summary>
public sealed record OutboxDeadLetter(
    int Id,
    string Topic,
    string Payload,
    DateTime CreatedAt,
    int AttemptCount,
    string? LastError,
    DateTime? DeadLetteredAt
);

/// <summary>
/// Доступ к таблице OutboxMessages через ADO.NET: у AuthService и RaceDirectorService
/// разные DbContext и разные CLR-типы, но схема таблицы одинаковая.
/// </summary>
public static class OutboxStore
{
    public static async Task<OutboxStats> ReadStatsAsync(
        DbContext db,
        CancellationToken ct = default
    )
    {
        await db.Database.OpenConnectionAsync(ct);
        try
        {
            await using var command = db.Database.GetDbConnection().CreateCommand();
            command.CommandText =
                """
                SELECT
                    COUNT(*) FILTER (WHERE "PublishedAt" IS NULL AND "DeadLetteredAt" IS NULL) AS "Pending",
                    COUNT(*) FILTER (WHERE "DeadLetteredAt" IS NOT NULL) AS "DeadLettered",
                    MIN("CreatedAt") FILTER (WHERE "PublishedAt" IS NULL AND "DeadLetteredAt" IS NULL) AS "OldestPendingAt"
                FROM "OutboxMessages";
                """;

            await using var reader = await command.ExecuteReaderAsync(ct);
            if (!await reader.ReadAsync(ct))
                return new OutboxStats(0, 0, 0);

            var pending = reader.GetInt64(0);
            var deadLettered = reader.GetInt64(1);
            var oldest = reader.IsDBNull(2) ? (DateTime?)null : reader.GetDateTime(2);
            var age = oldest is null
                ? 0
                : Math.Max(0, (DateTime.UtcNow - DateTime.SpecifyKind(oldest.Value, DateTimeKind.Utc)).TotalSeconds);

            return new OutboxStats(pending, deadLettered, age);
        }
        finally
        {
            await db.Database.CloseConnectionAsync();
        }
    }

    public static async Task<IReadOnlyList<OutboxDeadLetter>> ListDeadLettersAsync(
        DbContext db,
        int limit,
        CancellationToken ct = default
    )
    {
        limit = Math.Clamp(limit, 1, 500);

        await db.Database.OpenConnectionAsync(ct);
        try
        {
            await using var command = db.Database.GetDbConnection().CreateCommand();
            command.CommandText =
                """
                SELECT "Id", "Topic", "Payload", "CreatedAt", "AttemptCount", "LastError", "DeadLetteredAt"
                FROM "OutboxMessages"
                WHERE "DeadLetteredAt" IS NOT NULL
                ORDER BY "DeadLetteredAt" DESC, "Id" DESC
                LIMIT @limit;
                """;

            var limitParameter = command.CreateParameter();
            limitParameter.ParameterName = "limit";
            limitParameter.Value = limit;
            command.Parameters.Add(limitParameter);

            var result = new List<OutboxDeadLetter>(limit);
            await using var reader = await command.ExecuteReaderAsync(ct);
            while (await reader.ReadAsync(ct))
            {
                result.Add(
                    new OutboxDeadLetter(
                        reader.GetInt32(0),
                        reader.GetString(1),
                        reader.GetString(2),
                        reader.GetDateTime(3),
                        reader.GetInt32(4),
                        reader.IsDBNull(5) ? null : reader.GetString(5),
                        reader.IsDBNull(6) ? null : reader.GetDateTime(6)
                    )
                );
            }

            return result;
        }
        finally
        {
            await db.Database.CloseConnectionAsync();
        }
    }

    /// <summary>Возвращает dead-letter сообщение в очередь публикации с чистыми счётчиками.</summary>
    public static async Task<bool> RequeueAsync(
        DbContext db,
        int id,
        CancellationToken ct = default
    )
    {
        await db.Database.OpenConnectionAsync(ct);
        try
        {
            await using var command = db.Database.GetDbConnection().CreateCommand();
            command.CommandText =
                """
                UPDATE "OutboxMessages"
                SET "PublishedAt" = NULL,
                    "DeadLetteredAt" = NULL,
                    "AttemptCount" = 0,
                    "LastError" = NULL
                WHERE "Id" = @id AND "DeadLetteredAt" IS NOT NULL;
                """;

            var idParameter = command.CreateParameter();
            idParameter.ParameterName = "id";
            idParameter.Value = id;
            command.Parameters.Add(idParameter);

            return await command.ExecuteNonQueryAsync(ct) > 0;
        }
        finally
        {
            await db.Database.CloseConnectionAsync();
        }
    }

    /// <summary>
    /// Удаляет опубликованные сообщения старше publishedDays и dead-letter старше
    /// deadLetterDays. Ошибки и неподтверждённые сообщения не трогаются.
    /// </summary>
    public static async Task<(int Published, int DeadLettered)> CleanupAsync(
        DbContext db,
        int publishedDays,
        int deadLetterDays,
        CancellationToken ct = default
    )
    {
        var now = DateTime.UtcNow;
        var publishedBefore = now.AddDays(-Math.Max(1, publishedDays));
        var deadLetteredBefore = now.AddDays(-Math.Max(1, deadLetterDays));

        await db.Database.OpenConnectionAsync(ct);
        try
        {
            var published = await DeleteAsync(
                db,
                """
                DELETE FROM "OutboxMessages"
                WHERE "PublishedAt" IS NOT NULL AND "PublishedAt" < @before;
                """,
                publishedBefore,
                ct
            );

            var deadLettered = await DeleteAsync(
                db,
                """
                DELETE FROM "OutboxMessages"
                WHERE "DeadLetteredAt" IS NOT NULL AND "DeadLetteredAt" < @before;
                """,
                deadLetteredBefore,
                ct
            );

            return (published, deadLettered);
        }
        finally
        {
            await db.Database.CloseConnectionAsync();
        }
    }

    private static async Task<int> DeleteAsync(
        DbContext db,
        string sql,
        DateTime before,
        CancellationToken ct
    )
    {
        await using var command = db.Database.GetDbConnection().CreateCommand();
        command.CommandText = sql;

        var parameter = command.CreateParameter();
        parameter.ParameterName = "before";
        parameter.Value = before;
        command.Parameters.Add(parameter);

        return await command.ExecuteNonQueryAsync(ct);
    }
}

/// <summary>
/// Периодически публикует gauges outbox (pending, dead-letter, возраст старейшего).
/// Делегат чтения позволяет переиспользовать воркер в сервисах с разными DbContext.
/// </summary>
public sealed class OutboxMonitor(
    Func<CancellationToken, Task<OutboxStats>> readSnapshot,
    ILogger<OutboxMonitor> logger
) : BackgroundService
{
    private static readonly TimeSpan Interval = TimeSpan.FromSeconds(15);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                var snapshot = await readSnapshot(stoppingToken);
                AccWebMetrics.OutboxPending.Record(snapshot.Pending);
                AccWebMetrics.OutboxDeadLetters.Record(snapshot.DeadLettered);
                AccWebMetrics.OutboxOldestPendingAgeSeconds.Record(
                    snapshot.OldestPendingAgeSeconds
                );
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                // Метрики не должны ронять сервис: БД может быть временно недоступна.
                logger.LogWarning(ex, "Не удалось снять метрики outbox");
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

/// <summary>Раз в час чистит опубликованные и просроченные dead-letter сообщения outbox.</summary>
public sealed class OutboxRetentionService<TContext>(
    IServiceScopeFactory scopeFactory,
    IConfiguration configuration,
    ILogger<OutboxRetentionService<TContext>> logger
) : BackgroundService
    where TContext : DbContext
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var publishedDays = configuration.GetValue("Outbox:PublishedRetentionDays", 7);
        var deadLetterDays = configuration.GetValue("Outbox:DeadLetterRetentionDays", 30);

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                using var scope = scopeFactory.CreateScope();
                var db = scope.ServiceProvider.GetRequiredService<TContext>();
                var (published, deadLettered) = await OutboxStore.CleanupAsync(
                    db,
                    publishedDays,
                    deadLetterDays,
                    stoppingToken
                );

                if (published + deadLettered > 0)
                {
                    logger.LogInformation(
                        "Очистка outbox: опубликованных {Published}, dead-letter {DeadLettered}",
                        published,
                        deadLettered
                    );
                }
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Ошибка очистки outbox");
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

public static class OutboxMonitoringExtensions
{
    /// <summary>
    /// Регистрирует метрики outbox и retention-воркер для конкретного DbContext.
    /// </summary>
    public static IServiceCollection AddAccWebOutboxMonitoring<TContext>(
        this IServiceCollection services
    )
        where TContext : DbContext
    {
        services.AddHostedService(provider =>
        {
            var scopeFactory = provider.GetRequiredService<IServiceScopeFactory>();
            var logger = provider.GetRequiredService<ILogger<OutboxMonitor>>();

            return new OutboxMonitor(
                async ct =>
                {
                    using var scope = scopeFactory.CreateScope();
                    var db = scope.ServiceProvider.GetRequiredService<TContext>();
                    return await OutboxStore.ReadStatsAsync(db, ct);
                },
                logger
            );
        });

        services.AddHostedService<OutboxRetentionService<TContext>>();
        return services;
    }
}
