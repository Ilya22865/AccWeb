using System.Collections.Concurrent;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;

namespace Shared.Auth;

/// <summary>
/// Ключи подписи и проверки JWT.
///
/// Приоритет:
///   1) RS256 — если задан JwtSettings:PrivateKey (AuthService) или PublicKey (остальные);
///   2) HS256 — fallback на общий JwtSettings:Key для локальной разработки.
///
/// Приватный ключ нужен только AuthService. Остальные сервисы получают публичный ключ,
/// поэтому скомпрометированный сервис не может выпускать токены.
/// </summary>
public static class JwtKeys
{
    private static readonly ConcurrentDictionary<string, SecurityKey> Cache = new();

    private static readonly Regex PemBlocks = new(
        @"-----BEGIN [A-Z0-9 ]+-----[\s\S]*?-----END [A-Z0-9 ]+-----",
        RegexOptions.Compiled
    );

    public static SigningCredentials CreateSigningCredentials(IConfiguration configuration)
    {
        var settings = configuration.GetSection("JwtSettings");
        var privatePem =
            NormalizePem(settings["PrivateKey"]) ?? ReadPemFile(settings["PrivateKeyPath"]);

        if (privatePem is null)
        {
            var symmetric = Require(settings["Key"], "JwtSettings:Key");
            var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(symmetric));
            return new SigningCredentials(key, SecurityAlgorithms.HmacSha256);
        }

        var kid = settings["KeyId"] ?? "accweb-1";
        var rsaKey = GetRsaKey(privatePem, kid);
        return new SigningCredentials(rsaKey, SecurityAlgorithms.RsaSha256);
    }

    public static IReadOnlyList<SecurityKey> GetValidationKeys(IConfiguration configuration)
    {
        var settings = configuration.GetSection("JwtSettings");
        var kid = settings["KeyId"] ?? "accweb-1";
        var keys = new List<SecurityKey>();

        var publicPem =
            NormalizePem(settings["PublicKey"]) ?? ReadPemFile(settings["PublicKeyPath"]);
        var privatePem =
            NormalizePem(settings["PrivateKey"]) ?? ReadPemFile(settings["PrivateKeyPath"]);

        // AuthService может не иметь отдельного публичного ключа — выводим его из приватного.
        if (publicPem is null && privatePem is not null)
        {
            using var rsa = RSA.Create();
            rsa.ImportFromPem(privatePem);
            publicPem = rsa.ExportSubjectPublicKeyInfoPem();
        }

        if (publicPem is not null)
            keys.Add(GetRsaKey(publicPem, kid));

        // Старые публичные ключи на время ротации: JwtSettings:PreviousPublicKeys
        // (один или несколько PEM-блоков подряд).
        var previous = settings["PreviousPublicKeys"];
        if (!string.IsNullOrWhiteSpace(previous))
        {
            foreach (Match match in PemBlocks.Matches(previous))
            {
                var pem = NormalizePem(match.Value);
                if (pem is not null)
                    keys.Add(GetRsaKey(pem, $"previous-{keys.Count}"));
            }
        }

        if (keys.Count == 0)
        {
            var symmetric = Require(settings["Key"], "JwtSettings:Key");
            keys.Add(new SymmetricSecurityKey(Encoding.UTF8.GetBytes(symmetric)));
        }

        return keys;
    }

    private static RsaSecurityKey GetRsaKey(string pem, string kid) =>
        (RsaSecurityKey)
            Cache.GetOrAdd(
                $"{kid}:{pem}",
                _ =>
                {
                    var rsa = RSA.Create();
                    rsa.ImportFromPem(pem);
                    return new RsaSecurityKey(rsa) { KeyId = kid };
                }
            );

    /// <summary>Поддерживает PEM как с реальными переводами строк, так и с литералами \n.</summary>
    private static string? NormalizePem(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return null;

        var pem = value.Replace("\\n", "\n", StringComparison.Ordinal).Trim();
        return pem.Contains("BEGIN", StringComparison.Ordinal) ? pem : null;
    }

    private static string? ReadPemFile(string? path)
    {
        if (string.IsNullOrWhiteSpace(path) || !File.Exists(path))
            return null;

        return NormalizePem(File.ReadAllText(path));
    }

    private static string Require(string? value, string name) =>
        string.IsNullOrWhiteSpace(value)
            ? throw new InvalidOperationException($"{name} не задан.")
            : value;
}
