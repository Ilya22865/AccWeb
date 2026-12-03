using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Shared.Observability;

namespace Shared.Ops;

/// <summary>
/// Небольшой ops-API для разбора outbox: статистика, список dead-letter и
/// повторная постановка в очередь. Эндпоинты не регистрируются, пока не задан
/// OPS_API_KEY, и защищены заголовком X-Ops-Api-Key (сравнение за постоянное время).
/// </summary>
public static class OutboxOpsExtensions
{
    public const string ApiKeyHeader = "X-Ops-Api-Key";

    public static IEndpointRouteBuilder MapOutboxOps<TContext>(
        this IEndpointRouteBuilder endpoints,
        IConfiguration configuration
    )
        where TContext : DbContext
    {
        var apiKey = configuration["Ops:ApiKey"] ?? configuration["OPS_API_KEY"];
        if (string.IsNullOrWhiteSpace(apiKey))
            return endpoints;

        var group = endpoints.MapGroup("/internal/outbox");

        group.AddEndpointFilter(
            async (context, next) =>
            {
                var provided = context.HttpContext.Request.Headers[ApiKeyHeader].ToString();
                return FixedTimeEquals(provided, apiKey)
                    ? await next(context)
                    : Results.Unauthorized();
            }
        );

        group.MapGet(
            "/stats",
            async (IServiceScopeFactory scopeFactory, CancellationToken ct) =>
            {
                using var scope = scopeFactory.CreateScope();
                var db = scope.ServiceProvider.GetRequiredService<TContext>();
                return Results.Ok(await OutboxStore.ReadStatsAsync(db, ct));
            }
        );

        group.MapGet(
            "/dead-letters",
            async (int? limit, IServiceScopeFactory scopeFactory, CancellationToken ct) =>
            {
                using var scope = scopeFactory.CreateScope();
                var db = scope.ServiceProvider.GetRequiredService<TContext>();
                return Results.Ok(await OutboxStore.ListDeadLettersAsync(db, limit ?? 50, ct));
            }
        );

        group.MapPost(
            "/dead-letters/{id:int}/requeue",
            async (int id, IServiceScopeFactory scopeFactory, CancellationToken ct) =>
            {
                using var scope = scopeFactory.CreateScope();
                var db = scope.ServiceProvider.GetRequiredService<TContext>();
                var requeued = await OutboxStore.RequeueAsync(db, id, ct);
                return requeued
                    ? Results.Ok(new { id, requeued = true })
                    : Results.NotFound(new { id, requeued = false });
            }
        );

        return endpoints;
    }

    private static bool FixedTimeEquals(string provided, string expected)
    {
        var providedBytes = Encoding.UTF8.GetBytes(provided);
        var expectedBytes = Encoding.UTF8.GetBytes(expected);

        return providedBytes.Length == expectedBytes.Length
            && CryptographicOperations.FixedTimeEquals(providedBytes, expectedBytes);
    }
}
