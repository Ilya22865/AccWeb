using System.Text.Json.Serialization;
using DriverService.Infrastructure;
using DriverService.Modules.Drivers.Application;
using DriverService.Modules.Drivers.Contracts;
using DriverService.Modules.Drivers.Infrastructure;
using DriverService.Modules.Notifications;
using DriverService.Modules.Races;
using DriverService.Modules.Rating.Application;
using DriverService.Modules.Teams.Application;
using FluentValidation;
using FluentValidation.AspNetCore;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Shared.AspNetCore;
using Shared.Auth;
using Shared.Configuration;
using Shared.Health;
using Shared.Kafka;
using Shared.Observability;

var builder = WebApplication.CreateBuilder(args);

DotEnv.Load(builder.Configuration, "DRIVERS_CONNECTION_STRING");
builder.Logging.AddAccWebLogging(builder.Configuration);

var connectionString =
    builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException(
        "ConnectionStrings:DefaultConnection не задан. Проверь DRIVERS_CONNECTION_STRING в .env."
    );

builder.Services.AddDbContext<AppDbContext>(options => options.UseNpgsql(connectionString));
builder.Services.AddScoped<
    IDriverService,
    DriverService.Modules.Drivers.Application.DriverService
>();
builder.Services.AddScoped<ITeamService, DriverService.Modules.Teams.Application.TeamService>();
builder.Services.AddScoped<
    ITeamEntryService,
    DriverService.Modules.Teams.Application.TeamEntryService
>();
builder.Services.AddScoped<INotificationService, NotificationService>();
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
builder.Services.AddProblemDetails();
builder.Services.AddSingleton<KafkaConnection>();
builder.Services.AddAccWebObservability(builder.Configuration, "driver-service");
builder.Services.AddHostedService<UserRegisteredConsumer>();
builder.Services.AddHostedService<UserUpdatedConsumer>();
builder.Services.AddHostedService<RaceFinishedConsumer>();
builder.Services.AddHostedService<RaceCancelledConsumer>();
builder.Services.AddHostedService<NotificationCleanupService>();
builder.Services.AddHttpClient<IRaceDirectorClient, RaceDirectorClient>(client =>
{
    client.BaseAddress = new Uri(
        builder.Configuration["RaceDirector:BaseUrl"] ?? "http://localhost:5024"
    );
    client.Timeout = TimeSpan.FromSeconds(5);
});

builder.Services.AddMemoryCache();
builder.Services.AddFluentValidationAutoValidation();
builder.Services.AddValidatorsFromAssemblyContaining<UpdateProfileRequest>();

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
builder
    .Services.AddControllers()
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter());
    });

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

builder.Services.AddAccWebCors(builder.Configuration, builder.Environment.IsDevelopment());
builder.Services.AddAccWebRateLimiting(builder.Configuration);
builder.Services.AddAccWebHealthChecks<AppDbContext>();

var app = builder.Build();

// Отдельный режим для migration job: применить миграции и выйти.
if (args.Contains("--migrate", StringComparer.OrdinalIgnoreCase))
{
    using var migrationScope = app.Services.CreateScope();
    migrationScope.ServiceProvider.GetRequiredService<AppDbContext>().Database.Migrate();
    return;
}

app.UseAccWebProxy();
app.UseMiddleware<CorrelationIdMiddleware>();
app.UseMiddleware<RequestMetricsMiddleware>();
app.UseExceptionHandler();
app.UseAccWebSecurityHeaders();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseCors("AllowFrontend");
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();

// Для docker/CI: применить миграции при старте (MIGRATE_ON_STARTUP=true).
if (app.Configuration.GetValue<bool>("MigrateOnStartup"))
{
    using var migrationScope = app.Services.CreateScope();
    migrationScope.ServiceProvider.GetRequiredService<AppDbContext>().Database.Migrate();
}

app.MapAccWebHealthChecks();

app.Run();
