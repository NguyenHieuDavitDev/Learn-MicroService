using DepartmentsService.Entities;
using Microsoft.EntityFrameworkCore;

namespace DepartmentsService.Data;

public class DepartmentsDbContext : DbContext
{
    public DepartmentsDbContext(DbContextOptions<DepartmentsDbContext> options) : base(options) { }

    public DbSet<Department> Departments => Set<Department>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Department>(e =>
        {
            e.ToTable("Departments");
            e.HasKey(d => d.Id);
            e.HasIndex(d => d.Code).IsUnique();
            e.HasIndex(d => d.ParentId);
            e.Property(d => d.Code).HasMaxLength(50).IsUnicode(false).IsRequired();
            e.Property(d => d.Name).HasMaxLength(150).IsRequired();
            e.Property(d => d.Phone).HasMaxLength(20).IsUnicode(false);
            e.Property(d => d.Location).HasMaxLength(255);
            e.Property(d => d.CreatedAt).HasColumnType("datetime2(7)");
            e.Property(d => d.UpdatedAt).HasColumnType("datetime2(7)");

            e.HasOne(d => d.Parent)
                .WithMany(d => d.Children)
                .HasForeignKey(d => d.ParentId)
                .OnDelete(DeleteBehavior.Restrict);
        });
    }
}
