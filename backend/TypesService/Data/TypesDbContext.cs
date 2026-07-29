using Microsoft.EntityFrameworkCore;
using TypesService.Entities;

namespace TypesService.Data;

public class TypesDbContext : DbContext
{
    public TypesDbContext(DbContextOptions<TypesDbContext> options) : base(options) { }

    public DbSet<CatalogType> Types => Set<CatalogType>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<CatalogType>(e =>
        {
            e.ToTable("Types");
            e.HasKey(t => t.Id);
            e.HasIndex(t => t.Name).IsUnique();
            e.Property(t => t.Name).HasMaxLength(150).IsRequired();
            e.Property(t => t.Description).HasMaxLength(255);
            e.Property(t => t.CreatedAt).HasColumnType("datetime2(7)");
            e.Property(t => t.UpdatedAt).HasColumnType("datetime2(7)");
        });
    }
}
