using System.Net;
using System.Net.Http.Json;
using AuthService.Data;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;

namespace AccWeb.Tests;

/// <summary>
/// Поднимает AuthService в памяти: EF InMemory вместо PostgreSQL, без Kafka-воркеров.
/// Проверяет реальный HTTP-конвейер (middleware, ProblemDetails, cookies).
/// </summary>
public sealed class AuthApiFactory : WebApplicationFactory<AuthServiceApiMarker>
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");
        builder.ConfigureAppConfiguration(
            (_, config) =>
                config.AddInMemoryCollection(
                    new Dictionary<string, string?>
                    {
                        ["ConnectionStrings:DefaultConnection"] = "Host=unused",
                        ["JwtSettings:Key"] = "integration-test-key-with-enough-length",
                        ["JwtSettings:Issuer"] = "AccWeb",
                        ["JwtSettings:Audience"] = "AccWebClient",
                        ["Kafka:BootstrapServers"] = "127.0.0.1:1",
                        ["Cors:AllowedOrigins"] = "http://localhost:5500",
                        ["Ops:ApiKey"] = "test-ops-key",
                    }
                )
        );

        builder.ConfigureServices(services =>
        {
            // Убираем Npgsql-регистрацию целиком: options + провайдер.
            services.RemoveAll<DbContextOptions<AppDbContext>>();
            services.RemoveAll<AppDbContext>();
            services.RemoveAll<IDbContextOptionsConfiguration<AppDbContext>>();

            // Outbox и очистка токенов в тестах не нужны.
            services.RemoveAll<IHostedService>();

            services.AddDbContext<AppDbContext>(options =>
                options.UseInMemoryDatabase("accweb-auth-tests")
            );
        });
    }
}

public class AuthApiTests(AuthApiFactory factory) : IClassFixture<AuthApiFactory>
{
    [Fact]
    public async Task Liveness_does_not_require_database_or_kafka()
    {
        using var client = factory.CreateClient();

        var response = await client.GetAsync("/health/live");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task Refresh_returns_problem_details_for_unknown_token()
    {
        using var client = factory.CreateClient();

        var response = await client.PostAsJsonAsync(
            "/api/auth/refresh",
            new { refreshToken = "unknown" }
        );

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
    }

    [Fact]
    public async Task Outbox_ops_requires_api_key()
    {
        using var client = factory.CreateClient();

        var response = await client.GetAsync("/internal/outbox/stats");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Steam_login_sets_state_cookie_and_redirects_to_steam()
    {
        using var client = factory.CreateClient(
            new WebApplicationFactoryClientOptions { AllowAutoRedirect = false }
        );

        var response = await client.GetAsync("/api/auth/steam/login");

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);

        var location = Assert.IsType<Uri>(response.Headers.Location);
        Assert.Equal("steamcommunity.com", location.Host);

        // state едет внутри openid.return_to, поэтому сравниваем раскодированный query.
        var decodedQuery = Uri.UnescapeDataString(location.Query);
        Assert.Contains("openid.return_to=", decodedQuery);
        Assert.Contains("state=", decodedQuery);

        var setCookie = Assert.Single(response.Headers.GetValues("Set-Cookie"));
        Assert.Contains("accweb_steam_state=", setCookie);
        Assert.Contains("httponly", setCookie, StringComparison.OrdinalIgnoreCase);
    }
}
