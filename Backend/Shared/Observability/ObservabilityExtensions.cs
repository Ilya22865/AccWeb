using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using OpenTelemetry.Metrics;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;

namespace Shared.Observability;

public static class ObservabilityExtensions
{
    /// <summary>
    /// Регистрирует трассировку и метрики. Экспорт по OTLP включается только если
    /// задан Otel:Endpoint (OTEL_EXPORTER_OTLP_ENDPOINT): без коллектора приложение
    /// работает как обычно, а метрики остаются доступны через dotnet-counters.
    /// </summary>
    public static IServiceCollection AddAccWebObservability(
        this IServiceCollection services,
        IConfiguration configuration,
        string serviceName
    )
    {
        var endpoint = configuration["Otel:Endpoint"];

        services
            .AddOpenTelemetry()
            .ConfigureResource(resource => resource.AddService(serviceName))
            .WithTracing(tracing =>
            {
                tracing
                    .AddSource(AccWebMetrics.ActivitySourceName)
                    .AddAspNetCoreInstrumentation()
                    .AddHttpClientInstrumentation();

                if (Uri.TryCreate(endpoint, UriKind.Absolute, out var uri))
                    tracing.AddOtlpExporter(options => options.Endpoint = uri);
            })
            .WithMetrics(metrics =>
            {
                metrics
                    .AddMeter(AccWebMetrics.MeterName)
                    .AddAspNetCoreInstrumentation()
                    .AddHttpClientInstrumentation();

                if (Uri.TryCreate(endpoint, UriKind.Absolute, out var uri))
                    metrics.AddOtlpExporter(options => options.Endpoint = uri);
            });

        return services;
    }
}
