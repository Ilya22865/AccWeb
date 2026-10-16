using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;
using RaceDirectorService.Data;

// Создание построителя веб-приложения сервиса RaceDirectorService.
var builder = WebApplication.CreateBuilder(args);

// Регистрация DbContext с подключением к PostgreSQL (строка подключения DefaultConnection).
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("DefaultConnection")));

// Регистрация контроллеров; перечисления сериализуются как строки.
builder.Services.AddControllers()
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter());
    });

// Подключение Swagger для описания и тестирования API.
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// Настройка CORS-политики AllowFrontend (разрешает любой источник, заголовки и методы).
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowFrontend", policy =>
    {
        policy.AllowAnyOrigin()
              .AllowAnyHeader()
              .AllowAnyMethod();
    });
});

// Сборка приложения из зарегистрированных сервисов.
var app = builder.Build();

// В режиме разработки включаем Swagger UI.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

// Подключение CORS, маршрутизация контроллеров и запуск приложения.
app.UseCors("AllowFrontend");
app.MapControllers();
app.Run();