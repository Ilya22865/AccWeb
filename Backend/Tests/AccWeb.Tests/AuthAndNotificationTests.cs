using AuthService.Models;
using AuthService.Services;
using DriverService.Modules.Notifications;
using Shared.Domain;

namespace AccWeb.Tests;

public class TokenSecretsTests
{
    [Fact]
    public void Generated_secrets_are_unique_and_url_safe()
    {
        var values = Enumerable.Range(0, 50).Select(_ => TokenSecrets.Generate()).ToList();

        Assert.Equal(50, values.Distinct().Count());
        Assert.All(values, v =>
        {
            Assert.DoesNotContain('+', v);
            Assert.DoesNotContain('/', v);
            Assert.DoesNotContain('=', v);
        });
    }

    [Fact]
    public void Hash_is_deterministic_and_does_not_contain_the_value()
    {
        var value = TokenSecrets.Generate();

        var hash = TokenSecrets.Hash(value);

        Assert.Equal(hash, TokenSecrets.Hash(value));
        Assert.NotEqual(hash, TokenSecrets.Hash(value + "x"));
        Assert.Equal(64, hash.Length); // SHA-256 в hex
        Assert.DoesNotContain(value, hash);
    }
}

public class RefreshTokenTests
{
    [Fact]
    public void Revoke_marks_token_revoked_but_not_rotated_by_default()
    {
        var token = new RefreshToken();

        token.Revoke();

        Assert.True(token.IsRevoked);
        Assert.False(token.IsRotated);
        Assert.NotNull(token.RevokedAt);
    }

    [Fact]
    public void Rotated_flag_is_not_lost_by_a_second_revoke()
    {
        var token = new RefreshToken();
        token.Revoke(rotated: true);

        token.Revoke(); // например, logout после ротации

        Assert.True(token.IsRotated);
    }
}

public class NotificationTests
{
    [Fact]
    public void Create_trims_and_limits_text()
    {
        var n = Notification.Create(
            1,
            NotificationType.RaceFinished,
            "  Title  ",
            new string('x', 1000)
        );

        Assert.Equal("Title", n.Title);
        Assert.Equal(Notification.MaxBodyLength, n.Body!.Length);
    }

    [Fact]
    public void Create_requires_driver_and_title()
    {
        Assert.Throws<DomainException>(() =>
            Notification.Create(0, NotificationType.RaceFinished, "t")
        );
        Assert.Throws<DomainException>(() =>
            Notification.Create(1, NotificationType.RaceFinished, "  ")
        );
    }

    [Fact]
    public void MarkRead_is_idempotent()
    {
        var n = Notification.Create(1, NotificationType.RaceFinished, "t");
        Assert.Null(n.ReadAt);

        n.MarkRead();
        var first = n.ReadAt;
        n.MarkRead();

        Assert.NotNull(first);
        Assert.Equal(first, n.ReadAt);
    }
}
