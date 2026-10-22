using DriverService.Modules.Drivers.Domain;
using Microsoft.EntityFrameworkCore;
using Shared.Domain;

namespace DriverService.Modules.Drivers.Infrastructure;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<Driver> Drivers => Set<Driver>();
    public DbSet<RatingHistory> RatingHistories => Set<RatingHistory>();

    // Проставляет UpdatedAt при добавлении и изменении сущностей.
    public override Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        ApplyTimestamps();
        return base.SaveChangesAsync(cancellationToken);
    }

    public override int SaveChanges()
    {
        ApplyTimestamps();
        return base.SaveChanges();
    }

    private void ApplyTimestamps()
    {
        foreach (var entry in ChangeTracker.Entries<BaseEntity>())
        {
            if (entry.State is EntityState.Added or EntityState.Modified)
                entry.Entity.UpdatedAt = DateTime.UtcNow;
        }
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<Driver>().HasIndex(d => d.AuthUserId).IsUnique();
        modelBuilder.Entity<Driver>().HasIndex(d => d.SteamId).IsUnique();
        modelBuilder.Entity<Driver>().Property(d => d.Rating).HasDefaultValue(Driver.DefaultRating);
    }
}
