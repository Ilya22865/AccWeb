using System.Text.Json.Serialization;
using AuthService.Data;
using AuthService.Infrastructure;
using AuthService.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Shared.AspNetCore;
using Shared.Auth;
using Shared.Configuration;
using Shared.Health;
using Shared.Kafka;
using Shared.Observability;
using Shared.Ops;

var builder = WebApplication.CreateBuilder(args);

DotEnv.Load(builder.Configuration, "AUTH_CONNECTION_STRING");
builder.Logging.AddAccWebLogging(builder.Configuration);

var connectionString =
    builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException(
        "ConnectionStrings:DefaultConnection не задан. Проверь AUTH_CONNECTION_STRING в .env."
    );

builder.Services.AddDbContext<AppDbContext>(options => options.UseNpgsql(connectionString));

builder.Services.AddScoped<IAuthService, AuthService.Services.AuthService>();
builder.Services.AddScoped<ITokenGenerator, TokenGenerator>();
builder.Services.AddScoped<IEventPublisher, EventPublisher>();
builder.Services.AddHttpClient<ISteamAuthService, SteamAuthService>();

builder.Services.AddSingleton<KafkaConnection>();
builder.Services.AddAccWebObservability(builder.Configuration, "auth-service");

builder.Services.AddHostedService<OutboxPublisher>();
builder.Services.AddHostedService<AuthCleanupService>();
builder.Services.AddAccWebOutboxMonitoring<AppDbContext>();

var jwtSettings = builder.Configuration.GetSection("JwtSettings");
var issuer = jwtSettings["Issuer"];
var audience = jwtSettings["Audience"];

if (string.IsNullOrEmpty(issuer) || string.IsNullOrEmpty(audience))
{
    throw new InvalidOperationException(
        "JWT settings not configured. Задай JWT_ISSUER/JWT_AUDIENCE в .env."
    );
}

var validationKeys = JwtKeys.GetValidationKeys(builder.Configuration);
var useRsa = validationKeys.Any(k => k is RsaSecurityKey);

// Настраиваем JWT-аутентификацию и проверку параметров токена.
builder
    .Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = issuer,
            ValidateAudience = true,
            ValidAudience = audience,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            IssuerSigningKeys = validationKeys,
            ValidAlgorithms = useRsa
                ? [SecurityAlgorithms.RsaSha256]
                : [SecurityAlgorithms.HmacSha256],
            ClockSkew = TimeSpan.FromSeconds(30),
        };
    });

builder.Services.AddAuthorization();

// Контроллеры с сериализацией enum как строк.
builder
    .Services.AddControllers()
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter());
    });

// Swagger для документации API.
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

builder.Services.AddAccWebCors(builder.Configuration, builder.Environment.IsDevelopment());
builder.Services.AddAccWebRateLimiting(builder.Configuration);
builder.Services.AddAccWebHealthChecks<AppDbContext>();
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
builder.Services.AddProblemDetails();

var app = builder.Build();

// Отдельный режим для migration job: применить миграции и выйти.
if (args.Contains("--migrate", StringComparer.OrdinalIgnoreCase))
{
    using var migrationScope = app.Services.CreateScope();
    migrationScope.ServiceProvider.GetRequiredService<AppDbContext>().Database.Migrate();
    return;
}

// Включаем Swagger только в режиме разработки.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

// Собираем конвейер middleware: прокси, корреляция, ошибки, CORS, лимиты, auth.
app.UseAccWebProxy();
app.UseMiddleware<CorrelationIdMiddleware>();
app.UseMiddleware<RequestMetricsMiddleware>();
app.UseExceptionHandler();
app.UseAccWebSecurityHeaders();
app.UseCors("AllowFrontend");
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();
app.MapOutboxOps<AppDbContext>(app.Configuration);
// Для docker/CI: применить миграции при старте (MIGRATE_ON_STARTUP=true).
if (app.Configuration.GetValue<bool>("MigrateOnStartup"))
{
    using var migrationScope = app.Services.CreateScope();
    migrationScope.ServiceProvider.GetRequiredService<AppDbContext>().Database.Migrate();
}

app.MapAccWebHealthChecks();

app.Run();

// Маркер сборки для WebApplicationFactory в интеграционных тестах.
public sealed class AuthServiceApiMarker { }

