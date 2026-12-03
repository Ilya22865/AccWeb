using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace Shared.Observability;

/// <summary>
/// Опциональные структурные JSON-логи. Включаются LOG_JSON=true (или
/// Logging:Json=true) — удобно для Loki/ELK и парсинга в проде. По умолчанию
/// остаётся обычный человекочитаемый консольный формат.
/// </summary>
public static class LoggingExtensions
{
    public static ILoggingBuilder AddAccWebLogging(
        this ILoggingBuilder logging,
        IConfiguration configuration
    )
    {
        var json =
            configuration.GetValue<bool?>("Logging:Json")
            ?? IsTruthy(configuration["LOG_JSON"]);

        if (!json)
            return logging;

        // Заменяем стандартный консольный провайдер, иначе каждая запись
        // печаталась бы дважды — обычным текстом и JSON.
        logging.ClearProviders();
        logging.AddJsonConsole(options =>
        {
            options.IncludeScopes = true;
            options.UseUtcTimestamp = true;
            options.TimestampFormat = "yyyy-MM-ddTHH:mm:ss.fffZ";
        });

        return logging;
    }

    private static bool IsTruthy(string? value) =>
        value is not null
        && (
            value.Equals("1", StringComparison.Ordinal)
            || value.Equals("true", StringComparison.OrdinalIgnoreCase)
            || value.Equals("yes", StringComparison.OrdinalIgnoreCase)
        );
}
