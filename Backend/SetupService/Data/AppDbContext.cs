using Microsoft.EntityFrameworkCore;

namespace SetupService.Data;

// Контекст БД сервиса SetupService (PostgreSQL); пока не содержит наборов сущностей.
public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
}
