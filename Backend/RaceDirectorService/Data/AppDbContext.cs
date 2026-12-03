using Microsoft.EntityFrameworkCore;
using RaceDirectorService.Domain;
using Shared.Domain;

namespace RaceDirectorService.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<Race> Races => Set<Race>();
    public DbSet<RaceResult> RaceResults => Set<RaceResult>();
    public DbSet<OutboxMessage> OutboxMessages => Set<OutboxMessage>();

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
            // Оптимистическая блокировка: два одновременных start/finish не перезапишут друг друга.
            // Npgsql-конвенция маппит uint + IsRowVersion() на системную колонку xmin.
            race.Property<uint>("xmin").IsRowVersion();
            race.Property(r => r.Name).HasMaxLength(Race.MaxNameLength).IsRequired();
            race.Property(r => r.Track).HasMaxLength(Race.MaxTrackLength).IsRequired();
            race
                .Property(r => r.Description)
                .HasMaxLength(Race.MaxDescriptionLength);
            race.HasIndex(r => r.StartsAt);
            race.HasIndex(r => new { r.Status, r.StartsAt });
            race.HasMany(r => r.Results)
                .WithOne()
                .HasForeignKey(x => x.RaceId)
                .OnDelete(DeleteBehavior.Cascade);
            race.Navigation(r => r.Results).UsePropertyAccessMode(PropertyAccessMode.Field);
        });

        modelBuilder.Entity<RaceResult>(result =>
        {
            // Один пилот и одна позиция — один раз на гонку.
            result.HasIndex(x => new { x.RaceId, x.AuthUserId }).IsUnique();
            result.HasIndex(x => new { x.RaceId, x.Position }).IsUnique();
        });

        modelBuilder.Entity<OutboxMessage>(outbox =>
        {
            outbox.Property(m => m.Topic).HasMaxLength(200).IsRequired();
            outbox.Property(m => m.Payload).IsRequired();
            outbox.Property(m => m.LastError).HasMaxLength(1000);
            outbox.HasIndex(m => m.PublishedAt);
        });
    }
}
