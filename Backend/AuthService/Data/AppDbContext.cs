using AuthService.Models;
using Microsoft.EntityFrameworkCore;

namespace AuthService.Data
{
    public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
    {
        public DbSet<User> Users => Set<User>();
        public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();
        public DbSet<OutboxMessage> OutboxMessages => Set<OutboxMessage>();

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
