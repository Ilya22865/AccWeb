using Microsoft.EntityFrameworkCore;

namespace RaplayService.Data;

// Контекст БД сервиса RaplayService (PostgreSQL); пока не содержит наборов сущностей.
public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
}
