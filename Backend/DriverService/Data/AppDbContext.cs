using DriverService.Models;
using Microsoft.EntityFrameworkCore;

namespace DriverService.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<Driver> Drivers => Set<Driver>();
  
    protected override void OnModelCreating(ModelBuilder modelBuilder) {
      base.OnModelCreating(modelBuilder);

      modelBuilder.Entity<Driver>()
        .HasIndex(d => d.AuthUserId)
        .IsUnique();
      modelBuilder.Entity<Driver>()
        .HasIndex(d => d.SteamId)
        .IsUnique();
      modelBuilder.Entity<Driver>()
        .Property(d => d.Rating)
        .HasDefaultValue(Driver.DefaultRating);

    }
}
