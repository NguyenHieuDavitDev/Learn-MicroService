using Microsoft.EntityFrameworkCore;
using PermissionsService.Entities;

namespace PermissionsService.Data;

public class PermissionsDbContext : DbContext
{
    public PermissionsDbContext(DbContextOptions<PermissionsDbContext> options) : base(options) { }

    public DbSet<Permission> Permissions => Set<Permission>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Permission>(e =>
        {
            e.ToTable("Permissions");
            e.HasKey(p => p.Id);
            e.HasIndex(p => p.Code).IsUnique();
            e.Property(p => p.Code).HasMaxLength(100).IsUnicode(false).IsRequired();
            e.Property(p => p.Description).HasMaxLength(255).IsRequired();
            e.Property(p => p.CreatedAt).HasColumnType("datetime2(7)");
            e.Property(p => p.UpdatedAt).HasColumnType("datetime2(7)");
        });
    }
}
