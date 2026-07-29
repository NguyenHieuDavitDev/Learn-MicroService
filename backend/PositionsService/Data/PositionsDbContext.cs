using Microsoft.EntityFrameworkCore;
using PositionsService.Entities;

namespace PositionsService.Data;

public class PositionsDbContext : DbContext
{
    public PositionsDbContext(DbContextOptions<PositionsDbContext> options) : base(options) { }

    public DbSet<Position> Positions => Set<Position>();
    public DbSet<PositionPermission> PositionPermissions => Set<PositionPermission>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Position>(e =>
        {
            e.ToTable("Positions");
            e.HasKey(p => p.Id);
            e.HasIndex(p => p.Code).IsUnique();
            e.Property(p => p.Code).HasMaxLength(50).IsUnicode(false).IsRequired();
            e.Property(p => p.Name).HasMaxLength(150).IsRequired();
            e.Property(p => p.Description).HasMaxLength(255);
            e.Property(p => p.DefaultRoleName).HasMaxLength(50).IsUnicode(false);
            e.Property(p => p.CreatedAt).HasColumnType("datetime2(7)");
            e.Property(p => p.UpdatedAt).HasColumnType("datetime2(7)");
            e.HasMany(p => p.Permissions)
                .WithOne(pp => pp.Position)
                .HasForeignKey(pp => pp.PositionId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<PositionPermission>(e =>
        {
            e.ToTable("PositionPermissions");
            e.HasKey(pp => new { pp.PositionId, pp.PermissionId });
            e.HasIndex(pp => pp.PermissionId);
            e.Property(pp => pp.AssignedAt).HasColumnType("datetime2(7)");
        });
    }
}
