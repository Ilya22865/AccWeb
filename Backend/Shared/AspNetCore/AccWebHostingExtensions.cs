using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Shared.AspNetCore;

/// <summary>Единая настройка CORS, rate limiting, прокси и security-заголовков.</summary>
public static class AccWebHostingExtensions
{
    private static readonly string[] LocalOrigins =
    [
        "http://localhost:5500",
        "http://127.0.0.1:5500",
        "http://localhost:5173",
        "http://127.0.0.1:5173",
    ];

    /// <summary>
    /// CORS только для явно разрешённых origin. В Development без настройки
    /// разрешаются локальные адреса dev-консоли, в остальных средах — только конфиг.
    /// </summary>
    public static IServiceCollection AddAccWebCors(
        this IServiceCollection services,
        IConfiguration configuration,
        bool isDevelopment
    )
    {
        var configured = ReadOrigins(configuration);
        var origins = configured.Length > 0
            ? configured
            : isDevelopment
                ? LocalOrigins
                : [];

        services.AddCors(options =>
        {
            options.AddPolicy(
                "AllowFrontend",
                policy =>
                {
                    if (origins.Length == 0)
                    {
                        // Явно ничего не разрешаем: браузерные запросы с чужих origin будут отклонены.
                        policy.WithOrigins("https://invalid.local");
                        return;
                    }

                    policy.WithOrigins(origins).AllowAnyHeader().AllowAnyMethod();
                    if (!origins.Contains("*", StringComparer.Ordinal))
                        policy.AllowCredentials();
                }
            );
        });

        return services;
    }

    /// <summary>Доверяем X-Forwarded-* только когда сервис стоит за reverse proxy.</summary>
    public static IApplicationBuilder UseAccWebProxy(this IApplicationBuilder app)
    {
        var options = new ForwardedHeadersOptions
        {
            ForwardedHeaders =
                ForwardedHeaders.XForwardedFor
                | ForwardedHeaders.XForwardedProto
                | ForwardedHeaders.XForwardedHost,
        };
        // В docker/kubernetes адрес прокси заранее неизвестен. Если сервис доступен
        // напрямую из интернета, эти строки нужно убрать и задать KnownProxies.
        options.KnownIPNetworks.Clear();
        options.KnownProxies.Clear();

        return app.UseForwardedHeaders(options);
    }

    /// <summary>Базовые security-заголовки для API и Swagger.</summary>
    public static IApplicationBuilder UseAccWebSecurityHeaders(this IApplicationBuilder app) =>
        app.Use(
            async (context, next) =>
            {
                var headers = context.Response.Headers;
                headers["X-Content-Type-Options"] = "nosniff";
                headers["X-Frame-Options"] = "DENY";
                headers["Referrer-Policy"] = "no-referrer";
                headers["Permissions-Policy"] = "geolocation=(), microphone=(), camera=()";
                headers["Cross-Origin-Opener-Policy"] = "same-origin";

                await next();
            }
        );

    /// <summary>Глобальный лимит по IP + отдельный строгий лимит для auth-эндпоинтов.</summary>
    public static IServiceCollection AddAccWebRateLimiting(
        this IServiceCollection services,
        IConfiguration configuration
    )
    {
        var globalPermit = configuration.GetValue("RateLimiting:PermitLimit", 300);
        var authPermit = configuration.GetValue("RateLimiting:AuthPermitLimit", 20);

        services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;

            options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(context =>
            {
                var key = context.Connection.RemoteIpAddress?.ToString() ?? "unknown";
                return RateLimitPartition.GetFixedWindowLimiter(
                    key,
                    _ =>
                        new FixedWindowRateLimiterOptions
                        {
                            PermitLimit = globalPermit,
                            Window = TimeSpan.FromMinutes(1),
                            QueueLimit = 0,
                            AutoReplenishment = true,
                        }
                );
            });

            options.AddFixedWindowLimiter(
                "auth",
                limiter =>
                {
                    limiter.PermitLimit = authPermit;
                    limiter.Window = TimeSpan.FromMinutes(1);
                    limiter.QueueLimit = 0;
                    limiter.AutoReplenishment = true;
                }
            );
        });

        return services;
    }

    private static string[] ReadOrigins(IConfiguration configuration)
    {
        var section = configuration.GetSection("Cors:AllowedOrigins");
        var values = section.Get<string[]>();
        if (values is { Length: > 0 })
            return values
                .SelectMany(v => v.Split(',', StringSplitOptions.RemoveEmptyEntries))
                .Select(v => v.Trim().TrimEnd('/'))
                .Where(v => v.Length > 0)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToArray();

        var raw = configuration["Cors:AllowedOrigins"];
        return string.IsNullOrWhiteSpace(raw)
            ? []
            : raw.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
    }
}
