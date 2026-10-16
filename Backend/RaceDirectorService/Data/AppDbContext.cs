using Microsoft.EntityFrameworkCore;

namespace RaceDirectorService.Data;

// Контекст БД сервиса RaceDirectorService (PostgreSQL); пока не содержит наборов сущностей.
public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
}
