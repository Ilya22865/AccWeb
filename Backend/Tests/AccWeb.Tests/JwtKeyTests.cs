using System.Security.Cryptography;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;
using Shared.Auth;

namespace AccWeb.Tests;

public class JwtKeyTests
{
    [Fact]
    public void Rsa_keys_are_used_when_configured()
    {
        using var rsa = RSA.Create(2048);
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(
                new Dictionary<string, string?>
                {
                    ["JwtSettings:PrivateKey"] = rsa.ExportPkcs8PrivateKeyPem(),
                    ["JwtSettings:PublicKey"] = rsa.ExportSubjectPublicKeyInfoPem(),
                    ["JwtSettings:KeyId"] = "test-key",
                }
            )
            .Build();

        var credentials = JwtKeys.CreateSigningCredentials(configuration);
        var keys = JwtKeys.GetValidationKeys(configuration);

        Assert.Equal(SecurityAlgorithms.RsaSha256, credentials.Algorithm);
        var rsaKey = Assert.IsType<RsaSecurityKey>(Assert.Single(keys));
        Assert.Equal("test-key", rsaKey.KeyId);
    }

    [Fact]
    public void Symmetric_key_is_a_fallback_for_local_development()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(
                new Dictionary<string, string?>
                {
                    ["JwtSettings:Key"] = "local-development-key-with-enough-length",
                }
            )
            .Build();

        var credentials = JwtKeys.CreateSigningCredentials(configuration);
        var keys = JwtKeys.GetValidationKeys(configuration);

        Assert.Equal(SecurityAlgorithms.HmacSha256, credentials.Algorithm);
        Assert.IsType<SymmetricSecurityKey>(Assert.Single(keys));
    }

    [Fact]
    public void Previous_public_keys_are_parsed_as_separate_pem_blocks()
    {
        using var current = RSA.Create(2048);
        using var previous = RSA.Create(2048);
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(
                new Dictionary<string, string?>
                {
                    ["JwtSettings:PublicKey"] = current.ExportSubjectPublicKeyInfoPem(),
                    ["JwtSettings:PreviousPublicKeys"] =
                        previous.ExportSubjectPublicKeyInfoPem() + "\n" + current.ExportSubjectPublicKeyInfoPem(),
                }
            )
            .Build();

        var keys = JwtKeys.GetValidationKeys(configuration);

        Assert.Equal(3, keys.Count);
        Assert.All(keys, key => Assert.IsType<RsaSecurityKey>(key));
    }
}
