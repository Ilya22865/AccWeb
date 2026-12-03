using Confluent.Kafka;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Shared.Kafka;

namespace Shared.Health;

/// <summary>Проверка доступности PostgreSQL через DbContext сервиса.</summary>
public sealed class DbHealthCheck<TContext>(IServiceScopeFactory scopeFactory) : IHealthCheck
    where TContext : DbContext
{
    public async Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context,
        CancellationToken cancellationToken = default
    )
    {
        try
        {
            using var scope = scopeFactory.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<TContext>();
            return await db.Database.CanConnectAsync(cancellationToken)
                ? HealthCheckResult.Healthy("PostgreSQL доступен")
                : HealthCheckResult.Unhealthy("PostgreSQL недоступен");
        }
        catch (Exception ex)
        {
            return HealthCheckResult.Unhealthy("Ошибка подключения к PostgreSQL", ex);
        }
    }
}

/// <summary>Проверка доступности Kafka: метаданные брокера за 3 секунды.</summary>
public sealed class KafkaHealthCheck(KafkaConnection kafka) : IHealthCheck
{
    public Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context,
        CancellationToken cancellationToken = default
    )
    {
        try
        {
            using var admin = new AdminClientBuilder(
                new AdminClientConfig { BootstrapServers = kafka.BootstrapServers }
            ).Build();

            var metadata = admin.GetMetadata(TimeSpan.FromSeconds(3));
            return Task.FromResult(
                metadata.Brokers.Count > 0
                    ? HealthCheckResult.Healthy("Kafka доступна")
                    : HealthCheckResult.Unhealthy("Нет доступных брокеров Kafka")
            );
        }
        catch (Exception ex)
        {
            return Task.FromResult(HealthCheckResult.Unhealthy("Kafka недоступна", ex));
        }
    }
}

public static class AccWebHealthCheckExtensions
{
    public static IServiceCollection AddAccWebHealthChecks<TContext>(this IServiceCollection services)
        where TContext : DbContext =>
        services
            .AddHealthChecks()
            .AddCheck<DbHealthCheck<TContext>>("postgres", tags: ["ready"])
            .AddCheck<KafkaHealthCheck>("kafka", tags: ["ready"])
            .Services;

    /// <summary>
    /// /health/live — процесс жив; /health/ready — БД и Kafka доступны.
    /// /health оставлен для обратной совместимости с docker-compose.
    /// </summary>
    public static WebApplication MapAccWebHealthChecks(this WebApplication app)
    {
        app.MapHealthChecks(
            "/health/live",
            new HealthCheckOptions { Predicate = _ => false }
        );
        app.MapHealthChecks("/health/ready");
        app.MapGet("/health", () => Results.Ok(new { status = "ok" }));
        return app;
    }
}
