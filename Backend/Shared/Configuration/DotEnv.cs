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
        ("JWT_ISSUER",     "JwtSettings:Issuer"),
        ("JWT_AUDIENCE",   "JwtSettings:Audience"),
        ("KAFKA_BOOTSTRAP_SERVERS", "Kafka:BootstrapServers"),
        ("ADMIN_STEAM_IDS", "Admin:SteamIds"),
        ("HUNTER_API_KEY", "Hunter:ApiKey"),
        ("STEAM_REALM",      "Steam:Realm"),
        ("STEAM_RETURN_URL", "Steam:ReturnUrl"),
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
