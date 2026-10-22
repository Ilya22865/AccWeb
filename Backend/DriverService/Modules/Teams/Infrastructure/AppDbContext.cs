using DriverService.Modules.Teams.Domain;
using Microsoft.EntityFrameworkCore;

namespace DriverService.Modules.Teams.Infrastructure;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<Team> Teams => Set<Team>();
    public DbSet<TeamMember> TeamMembers => Set<TeamMember>();
    public DbSet<TeamInvitation> TeamInvitations => Set<TeamInvitation>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<TeamMember>().HasKey(m => new { m.TeamId, m.DriverId });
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
    }
}
