using AuthService.Entities;
using Microsoft.EntityFrameworkCore;

namespace AuthService.Data;

public class AuthDbContext : DbContext
{
    public AuthDbContext(DbContextOptions<AuthDbContext> options) : base(options) { }

    public DbSet<AuthToken> AuthTokens => Set<AuthToken>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<AuthToken>(e =>
        {
            e.ToTable("AuthTokens");
            e.HasKey(t => t.Id);

            // Access JWT có thể dài — không index được trên varchar(max)
            e.Property(t => t.AccessToken).HasColumnType("varchar(max)").IsRequired();
            // Refresh token (Base64 ~88 ký tự) — varchar cố định để index lookup
            e.Property(t => t.RefreshToken).HasMaxLength(255).IsUnicode(false).IsRequired();
            e.Property(t => t.ExpiredAt).HasColumnType("datetime2(7)");
            e.Property(t => t.RevokedAt).HasColumnType("datetime2(7)");
            e.Property(t => t.CreatedAt).HasColumnType("datetime2(7)");

            e.HasIndex(t => t.UserId);
            e.HasIndex(t => t.RefreshToken);
            e.Ignore(t => t.IsActive);
        });
    }
}
