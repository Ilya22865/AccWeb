using System.Diagnostics;
using System.Diagnostics.Metrics;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace Shared.Observability;

/// <summary>
/// Считает HTTP-запросы и их длительность с предсказуемыми именами метрик.
/// Нужен, чтобы алерты и дашборды не зависели от версии семантических конвенций
/// в OpenTelemetry.Instrumentation.AspNetCore.
/// </summary>
public sealed class RequestMetricsMiddleware(RequestDelegate next)
{
    public async Task InvokeAsync(HttpContext context)
    {
        var startedAt = Stopwatch.GetTimestamp();
        try
        {
            await next(context);
        }
        finally
        {
            var elapsedSeconds = Stopwatch.GetElapsedTime(startedAt).TotalSeconds;
            var route =
                (context.GetEndpoint() as RouteEndpoint)?.RoutePattern.RawText
                ?? context.Request.Path.Value
                ?? "unknown";

            var tags = new TagList
            {
                { "method", context.Request.Method },
                { "status_code", context.Response.StatusCode },
                { "route", route },
            };

            AccWebMetrics.HttpRequests.Add(1, tags);
            AccWebMetrics.HttpRequestDuration.Record(elapsedSeconds, tags);
        }
    }
}
