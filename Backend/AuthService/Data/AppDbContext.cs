using AuthService.Models;
using Microsoft.EntityFrameworkCore;
using Shared.Domain;

namespace AuthService.Data
{
    public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
    {
        public DbSet<User> Users => Set<User>();
        public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();
        public DbSet<OutboxMessage> OutboxMessages => Set<OutboxMessage>();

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

        // Настраивает схему БД (уникальность SteamId пользователя, индексы outbox).
        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            modelBuilder.Entity<User>().HasIndex(u => u.SteamId).IsUnique();

            // Outbox: индекс для быстрого поиска неопубликованных сообщений.
            modelBuilder
                .Entity<OutboxMessage>()
                .HasIndex(o => new { o.PublishedAt, o.CreatedAt })
                .HasFilter("\"PublishedAt\" IS NULL");
        }
    }
}
