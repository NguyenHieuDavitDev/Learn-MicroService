using UsersService.Entities;
using Microsoft.EntityFrameworkCore;

namespace UsersService.Data;

public class UsersDbContext : DbContext
{
    public UsersDbContext(DbContextOptions<UsersDbContext> options) : base(options) { }

    public DbSet<AppUser> Users => Set<AppUser>();
    public DbSet<UserPosition> UserPositions => Set<UserPosition>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<AppUser>(e =>
        {
            e.ToTable("Users");
            e.HasKey(u => u.Id);

            e.Property(u => u.Username).HasMaxLength(50).IsUnicode(false).IsRequired();
            e.Property(u => u.PasswordHash).HasMaxLength(255).IsUnicode(false).IsRequired();
            e.Property(u => u.Status).HasColumnType("tinyint");
            e.Property(u => u.PasswordVersion).HasMaxLength(255).IsUnicode(false).IsRequired();
            e.Property(u => u.LastLoginAt).HasColumnType("datetime2(7)");
            e.Property(u => u.LastPasswordChangedAt).HasColumnType("datetime2(7)");
            e.Property(u => u.CreatedAt).HasColumnType("datetime2(7)");
            e.Property(u => u.UpdatedAt).HasColumnType("datetime2(7)");

            e.Property(u => u.Email).HasMaxLength(120);
            e.Property(u => u.FullName).HasMaxLength(120);

            e.HasIndex(u => u.Username).IsUnique();
            e.HasIndex(u => u.Email).IsUnique();
            e.HasIndex(u => u.StudentId)
                .IsUnique()
                .HasFilter("[StudentId] IS NOT NULL");

            e.Ignore(u => u.CanLogin);

            e.HasMany<UserPosition>()
                .WithOne(up => up.User)
                .HasForeignKey(up => up.UserId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<UserPosition>(e =>
        {
            e.ToTable("UserPositions");
            e.HasKey(up => new { up.UserId, up.PositionId });
            e.HasIndex(up => up.PositionId);
            e.Property(up => up.AssignedAt).HasColumnType("datetime2(7)");
        });
    }
}
