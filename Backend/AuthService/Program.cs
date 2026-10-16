using System.Text;
using System.Text.Json.Serialization;
using AuthService.Data;
using AuthService.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Shared.Configuration;
using Shared.Kafka;

var builder = WebApplication.CreateBuilder(args);

// Загружаем переменные окружения из .env (в т.ч. строку подключения AUTH_CONNECTION_STRING).
DotEnv.Load(builder.Configuration, "AUTH_CONNECTION_STRING");

var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException(
        "ConnectionStrings:DefaultConnection не задан. Проверь AUTH_CONNECTION_STRING в .env.");

// Регистрируем DbContext PostgreSQL.
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseNpgsql(connectionString));

// Регистрируем сервисы приложения (аутентификация, валидация, токены, события, Steam).
builder.Services.AddScoped<IAuthService, AuthService.Services.AuthService>();
builder.Services.AddScoped<IEmailValidator, EmailValidator>();
builder.Services.AddScoped<ITokenGenerator, TokenGenerator>();
builder.Services.AddScoped<IEventPublisher, EventPublisher>();
builder.Services.AddHttpClient<ISteamAuthService, SteamAuthService>();

// Kafka-подключение как синглтон.
builder.Services.AddSingleton<KafkaConnection>();

// Читаем и проверяем обязательные настройки JWT.
var jwtSettings = builder.Configuration.GetSection("JwtSettings");
var key = jwtSettings["Key"];
var issuer = jwtSettings["Issuer"];
var audience = jwtSettings["Audience"];

if (string.IsNullOrEmpty(key) || string.IsNullOrEmpty(issuer) || string.IsNullOrEmpty(audience))
{
    throw new InvalidOperationException(
        "JWT settings not configured. Задай JWT_KEY/JWT_ISSUER/JWT_AUDIENCE в .env.");
}

// Настраиваем JWT-аутентификацию и проверку параметров токена.
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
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
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(key))
        };
    });

builder.Services.AddAuthorization();

// Контроллеры с сериализацией enum как строк.
builder.Services.AddControllers()
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter());
    });

// Swagger для документации API.
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// CORS-политика для фронтенда.
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowFrontend", policy =>
    {
        policy.AllowAnyOrigin()
              .AllowAnyHeader()
              .AllowAnyMethod();
    });
});

var app = builder.Build();

// Включаем Swagger только в режиме разработки.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

// Собираем конвейер middleware: CORS, аутентификация, авторизация, маршруты.
app.UseCors("AllowFrontend");
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();
app.Run();