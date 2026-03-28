using AuthService.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace AuthService.Infrastructure.Data;

public class AuthDbContext : DbContext
{
    public AuthDbContext(DbContextOptions<AuthDbContext> options) : base(options) { }

    public DbSet<User> Users => Set<User>();
    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();
    public DbSet<RevokedToken> RevokedTokens => Set<RevokedToken>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // ── User ──────────────────────────────────────────────────
        modelBuilder.Entity<User>(entity =>
        {
            entity.ToTable("Users");
            entity.HasKey(u => u.Id);
            entity.Property(u => u.Name).HasMaxLength(100).IsRequired();
            entity.Property(u => u.Email).HasMaxLength(255).IsRequired();
            entity.HasIndex(u => u.Email).IsUnique();
            entity.Property(u => u.PasswordHash).IsRequired();
            entity.Property(u => u.Role).HasMaxLength(50).IsRequired().HasDefaultValue("User");
            entity.Property(u => u.CreatedAt).IsRequired();
        });

        // ── RefreshToken ──────────────────────────────────────────
        modelBuilder.Entity<RefreshToken>(entity =>
        {
            entity.ToTable("RefreshTokens");
            entity.HasKey(rt => rt.Id);
            entity.Property(rt => rt.Token).HasMaxLength(512).IsRequired();
            entity.HasIndex(rt => rt.Token).IsUnique();
            entity.Property(rt => rt.CreatedByIp).HasMaxLength(50).IsRequired();
            entity.Property(rt => rt.RevokedByIp).HasMaxLength(50);
            entity.Property(rt => rt.ReplacedByToken).HasMaxLength(512);

            entity.HasOne(rt => rt.User)
                  .WithMany(u => u.RefreshTokens)
                  .HasForeignKey(rt => rt.UserId)
                  .OnDelete(DeleteBehavior.Cascade);
        });

        // ── RevokedToken ──────────────────────────────────────────
        modelBuilder.Entity<RevokedToken>(entity =>
        {
            entity.ToTable("RevokedTokens");
            entity.HasKey(r => r.Id);
            entity.Property(r => r.Jti).HasMaxLength(128).IsRequired();
            entity.HasIndex(r => r.Jti).IsUnique();
            entity.Property(r => r.RevokedAt).IsRequired();
            entity.Property(r => r.ExpiresAt).IsRequired();
        });
    }
}
