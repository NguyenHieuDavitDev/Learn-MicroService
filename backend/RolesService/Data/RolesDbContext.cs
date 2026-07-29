using RolesService.Entities;
using Microsoft.EntityFrameworkCore;

namespace RolesService.Data;

public class RolesDbContext : DbContext
{
    public RolesDbContext(DbContextOptions<RolesDbContext> options) : base(options) { }

    public DbSet<AppRole> Roles => Set<AppRole>();
    public DbSet<RolePermission> RolePermissions => Set<RolePermission>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<AppRole>(e =>
        {
            e.ToTable("Roles");
            e.HasIndex(r => r.Name).IsUnique();
            e.Property(r => r.Name).HasMaxLength(50);
            e.Property(r => r.Description).HasMaxLength(200);
            e.HasMany(r => r.Permissions)
                .WithOne(rp => rp.Role)
                .HasForeignKey(rp => rp.RoleId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<RolePermission>(e =>
        {
            e.ToTable("RolePermissions");
            e.HasKey(rp => new { rp.RoleId, rp.PermissionId });
            e.Property(rp => rp.AssignedAt).HasColumnType("datetime2(7)");
            e.HasIndex(rp => rp.PermissionId);
        });
    }
}
