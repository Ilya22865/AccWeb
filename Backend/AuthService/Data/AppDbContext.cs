using AuthService.Models;
using Microsoft.EntityFrameworkCore;

namespace AuthService.Data
{
    // Контекст БД AuthService: пользователи и их refresh-токены.
    public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
    {
        public DbSet<User> Users => Set<User>();
        public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();

        // Настраивает схему БД (уникальность SteamId пользователя).
        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // SteamId — ключ идентичности, приходящий из Steam OpenID. Должен быть уникален.
            modelBuilder.Entity<User>().HasIndex(u => u.SteamId).IsUnique();
        }
    }
}
