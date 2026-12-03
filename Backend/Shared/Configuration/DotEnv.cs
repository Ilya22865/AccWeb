using Microsoft.Extensions.Configuration;

namespace Shared.Configuration;

/// <summary>
/// Раскладывает «плоские» переменные окружения в конфигурацию приложения в .NET-нотации
/// (иерархия через ':'), чтобы одни и те же имена работали и локально, и в Docker.
///
/// Источники (в порядке приоритета, побеждает последний):
///   1) файл .env — находят вверх по каталогам; так работает `dotnet run` на хосте;
///   2) переменные окружения процесса — так работают контейнеры (docker-compose передаёт .env).
///
/// Это заменяет user-secrets: один .env для разработки и хостинга.
/// </summary>
public static class DotEnv
{
    /// <summary>Общие для всех сервисов настройки: имя переменной → ключ конфигурации .NET.</summary>
    private static readonly (string Env, string Config)[] Shared =
    [
        ("JWT_KEY",        "JwtSettings:Key"),
        ("JWT_PRIVATE_KEY", "JwtSettings:PrivateKey"),
        ("JWT_PRIVATE_KEY_PATH", "JwtSettings:PrivateKeyPath"),
        ("JWT_PUBLIC_KEY", "JwtSettings:PublicKey"),
        ("JWT_PUBLIC_KEY_PATH", "JwtSettings:PublicKeyPath"),
        ("JWT_PREVIOUS_PUBLIC_KEYS", "JwtSettings:PreviousPublicKeys"),
        ("JWT_KEY_ID",     "JwtSettings:KeyId"),
        ("JWT_ISSUER",     "JwtSettings:Issuer"),
        ("JWT_AUDIENCE",   "JwtSettings:Audience"),
        ("KAFKA_BOOTSTRAP_SERVERS", "Kafka:BootstrapServers"),
        ("KAFKA_PARTITIONS", "Kafka:Partitions"),
        ("KAFKA_REPLICATION_FACTOR", "Kafka:ReplicationFactor"),
        ("OTEL_EXPORTER_OTLP_ENDPOINT", "Otel:Endpoint"),
        ("LOG_JSON", "Logging:Json"),
        ("OPS_API_KEY", "Ops:ApiKey"),
        ("OUTBOX_PUBLISHED_RETENTION_DAYS", "Outbox:PublishedRetentionDays"),
        ("OUTBOX_DEAD_LETTER_RETENTION_DAYS", "Outbox:DeadLetterRetentionDays"),
        ("CORS_ALLOWED_ORIGINS", "Cors:AllowedOrigins"),
        ("RATE_LIMIT_PERMIT", "RateLimiting:PermitLimit"),
        ("RATE_LIMIT_AUTH_PERMIT", "RateLimiting:AuthPermitLimit"),
        ("ADMIN_STEAM_IDS", "Admin:SteamIds"),
        ("STEAM_REALM",      "Steam:Realm"),
        ("STEAM_RETURN_URL", "Steam:ReturnUrl"),
        ("FRONTEND_CALLBACK_URL", "Frontend:CallbackUrl"),
        ("MIGRATE_ON_STARTUP", "MigrateOnStartup"),
    ];

    /// <summary>
    /// Добавляет значения в конфигурацию поверх остальных источников.
    /// </summary>
    /// <param name="configuration">builder.Configuration.</param>
    /// <param name="connectionStringEnvKey">
    /// Имя переменной со строкой подключения этого сервиса (например, AUTH_CONNECTION_STRING).
    /// Кладётся в ConnectionStrings:DefaultConnection.
    /// </param>
    public static void Load(IConfigurationBuilder configuration, string connectionStringEnvKey)
    {
        var raw = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        // 1) значения из .env (локальная разработка)
        var path = FindFile();
        if (path is not null)
        {
            foreach (var (key, value) in Read(path))
                raw[key] = value;
        }

        // 2) поверх — переменные окружения процесса (docker/прод)
        foreach (var envKey in AllEnvKeys(connectionStringEnvKey))
        {
            var value = Environment.GetEnvironmentVariable(envKey);
            if (!string.IsNullOrEmpty(value))
                raw[envKey] = value;
        }

        // 3) перекладываем в ключи конфигурации
        var values = new Dictionary<string, string?>();
        foreach (var (envKey, configKey) in Shared)
        {
            if (raw.TryGetValue(envKey, out var value) && value.Length > 0)
                values[configKey] = value;
        }

        if (raw.TryGetValue(connectionStringEnvKey, out var connectionString) && connectionString.Length > 0)
            values["ConnectionStrings:DefaultConnection"] = connectionString;

        if (values.Count > 0)
            configuration.AddInMemoryCollection(values);
    }

    // Перечисляет все имена переменных окружения, которые читает Load.
    private static IEnumerable<string> AllEnvKeys(string connectionStringEnvKey)
    {
        foreach (var (envKey, _) in Shared)
            yield return envKey;

        yield return connectionStringEnvKey;
    }

    /// <summary>Ищет .env, поднимаясь от каталога сборки к корню репозитория.</summary>
    private static string? FindFile()
    {
        for (var dir = new DirectoryInfo(AppContext.BaseDirectory); dir is not null; dir = dir.Parent)
        {
            var path = Path.Combine(dir.FullName, ".env");
            if (File.Exists(path))
                return path;
        }

        return null;
    }

    /// <summary>Простой парсер .env: строки KEY=VALUE, строки с # игнорируются, кавычки снимаются.</summary>
    private static Dictionary<string, string> Read(string path)
    {
        var result = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        foreach (var raw in File.ReadAllLines(path))
        {
            var line = raw.Trim();
            if (line.Length == 0 || line.StartsWith('#'))
                continue;

            var separator = line.IndexOf('=');
            if (separator <= 0)
                continue;

            var key = line[..separator].Trim();
            var value = line[(separator + 1)..].Trim();

            // Снимаем обрамляющие кавычки: KEY="value" / KEY='value'
            if (value.Length >= 2 && value[0] == value[^1] && (value[0] == '"' || value[0] == '\''))
                value = value[1..^1];

            result[key] = value;
        }

        return result;
    }
}
