using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.WebUtilities;

namespace AuthService.Services;

/// <summary>Генерация и хеширование секретов (refresh-токены, одноразовые коды).</summary>
public static class TokenSecrets
{
    public static string Generate(int bytes = 48) =>
        WebEncoders.Base64UrlEncode(RandomNumberGenerator.GetBytes(bytes));

    // Значения случайные и длинные, поэтому обычного SHA-256 без соли достаточно.
    public static string Hash(string value) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(value)));
}
