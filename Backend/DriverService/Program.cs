using System.Text;
using System.Text.Json.Serialization;
using DriverService.Data;
using DriverService.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Shared.Configuration;
using Shared.Kafka;

var builder = WebApplication.CreateBuilder(args);

// Загружает переменные окружения из .env в конфигурацию.
DotEnv.Load(builder.Configuration, "DRIVERS_CONNECTION_STRING");

var connectionString =
    builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException(
        "ConnectionStrings:DefaultConnection не задан. Проверь DRIVERS_CONNECTION_STRING в .env."
    );

// Регистрирует EF Core контекст с подключением к PostgreSQL.
builder.Services.AddDbContext<AppDbContext>(options => options.UseNpgsql(connectionString));

// Регистрирует сервис профиля пилота.
builder.Services.AddScoped<IDriverService, DriverService.Services.DriverService>();

// Регистрирует Kafka-подключение и hosted-сервисы-консьюмеры событий пользователей.
builder.Services.AddSingleton<KafkaConnection>();
builder.Services.AddHostedService<UserRegisteredConsumer>();
builder.Services.AddHostedService<UserUpdatedConsumer>();

// Читает настройки JWT из конфигурации и проверяет их наличие.
var jwtSettings = builder.Configuration.GetSection("JwtSettings");
var key = jwtSettings["Key"];
var issuer = jwtSettings["Issuer"];
var audience = jwtSettings["Audience"];

if (string.IsNullOrEmpty(key) || string.IsNullOrEmpty(issuer) || string.IsNullOrEmpty(audience))
{
    throw new InvalidOperationException(
        "JWT settings not configured. Задай JWT_KEY/JWT_ISSUER/JWT_AUDIENCE в .env."
    );
}

// Настраивает аутентификацию по JWT Bearer с проверкой подписи и срока жизни.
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
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(key)),
        };
    });

// Включает авторизацию и регистрирует контроллеры с сериализацией enum в строки.
builder.Services.AddAuthorization();
builder
    .Services.AddControllers()
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter());
    });

// Настраивает Swagger/OpenAPI для документации API.
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// Настраивает CORS-политику для доступа с фронтенда.
builder.Services.AddCors(options =>
{
    options.AddPolicy(
        "AllowFrontend",
        policy =>
        {
            policy.AllowAnyOrigin().AllowAnyHeader().AllowAnyMethod();
        }
    );
});

var app = builder.Build();

// Показывает Swagger UI в среде разработки.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

// Подключает middleware: CORS, аутентификацию, авторизацию и маршрутизацию контроллеров.
app.UseCors("AllowFrontend");
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();
app.Run();
