using DriverService.Modules.Drivers.Domain;
using DriverService.Modules.Teams.Domain;
using Microsoft.EntityFrameworkCore;
using Shared.Domain;

namespace DriverService.Modules.Drivers.Infrastructure;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<Driver> Drivers => Set<Driver>();
    public DbSet<RatingHistory> RatingHistories => Set<RatingHistory>();

    public DbSet<Team> Teams => Set<Team>();
    public DbSet<TeamMember> TeamMembers => Set<TeamMember>();
    public DbSet<TeamInvitation> TeamInvitations => Set<TeamInvitation>();
    public DbSet<TeamEntry> TeamEntries => Set<TeamEntry>();
    public DbSet<TeamEntryDriver> TeamEntryDrivers => Set<TeamEntryDriver>();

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

        modelBuilder
            .Entity<TeamMember>()
            .HasIndex(m => new { m.TeamId, m.DriverId })
            .IsUnique()
            .HasFilter("\"LeftAt\" IS NULL");
        modelBuilder
            .Entity<TeamMember>()
            .HasOne(m => m.Team)
            .WithMany(t => t.Members)
            .HasForeignKey(m => m.TeamId);
        modelBuilder
            .Entity<TeamMember>()
            .HasOne(m => m.Driver)
            .WithMany(d => d.TeamMemberships)
            .HasForeignKey(m => m.DriverId);
        modelBuilder
            .Entity<TeamInvitation>()
            .HasIndex(i => new { i.TeamId, i.InvitedDriverId })
            .IsUnique()
            .HasFilter("\"Status\" = 0");
        modelBuilder
            .Entity<Team>()
            .HasOne(t => t.Owner)
            .WithMany(d => d.OwnedTeams)
            .HasForeignKey(t => t.OwnerId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<TeamEntry>(entry =>
        {
            entry
                .HasIndex(e => new { e.TeamId, e.RaceId, e.Slot })
                .IsUnique();
            entry.Property(e => e.Name).HasMaxLength(TeamEntry.MaxNameLength).IsRequired();
            entry
                .Property(e => e.CarNumber)
                .HasMaxLength(TeamEntry.MaxCarNumberLength);
            entry
                .HasOne(e => e.Team)
                .WithMany()
                .HasForeignKey(e => e.TeamId)
                .OnDelete(DeleteBehavior.Cascade);
            entry.ToTable(t =>
                t.HasCheckConstraint("CK_TeamEntries_Slot", "\"Slot\" BETWEEN 1 AND 2")
            );
        });

        modelBuilder.Entity<TeamEntryDriver>(driver =>
        {
            driver.HasIndex(d => new { d.RaceId, d.DriverId }).IsUnique();
            driver
                .HasOne(d => d.TeamEntry)
                .WithMany(e => e.Drivers)
                .HasForeignKey(d => d.TeamEntryId)
                .OnDelete(DeleteBehavior.Cascade);
            driver
                .HasOne(d => d.Driver)
                .WithMany()
                .HasForeignKey(d => d.DriverId)
                .OnDelete(DeleteBehavior.Cascade);
        });
    }
}
