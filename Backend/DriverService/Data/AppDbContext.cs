using DriverService.Models;
using Microsoft.EntityFrameworkCore;

namespace DriverService.Data;

// EF Core контекст БД сервиса пилотов: набор Drivers и его настройка.
public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<Driver> Drivers => Set<Driver>();
    public DbSet<RatingHistory> RatingHistories => Set<RatingHistory>();

    // Настраивает уникальные индексы AuthUserId/SteamId и рейтинг по умолчанию.
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<Driver>().HasIndex(d => d.AuthUserId).IsUnique();
        modelBuilder.Entity<Driver>().HasIndex(d => d.SteamId).IsUnique();
        modelBuilder.Entity<Driver>().Property(d => d.Rating).HasDefaultValue(Driver.DefaultRating);
    }
}
