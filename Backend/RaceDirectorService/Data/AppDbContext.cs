using Microsoft.EntityFrameworkCore;
using RaceDirectorService.Domain;
using Shared.Domain;

namespace RaceDirectorService.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<Race> Races => Set<Race>();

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

        modelBuilder.Entity<Race>(race =>
        {
            race.Property(r => r.Name).HasMaxLength(Race.MaxNameLength).IsRequired();
            race.Property(r => r.Track).HasMaxLength(Race.MaxTrackLength).IsRequired();
            race
                .Property(r => r.Description)
                .HasMaxLength(Race.MaxDescriptionLength);
            race.HasIndex(r => r.StartsAt);
            race.HasIndex(r => new { r.Status, r.StartsAt });
        });
    }
}
