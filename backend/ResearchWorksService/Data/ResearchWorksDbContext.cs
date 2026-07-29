using Microsoft.EntityFrameworkCore;
using ResearchWorksService.Entities;

namespace ResearchWorksService.Data;

public class ResearchWorksDbContext : DbContext
{
    public ResearchWorksDbContext(DbContextOptions<ResearchWorksDbContext> options) : base(options) { }

    public DbSet<ResearchWork> ResearchWorks => Set<ResearchWork>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<ResearchWork>(e =>
        {
            e.ToTable("ResearchWorks");
            e.HasKey(x => x.Id);
            e.HasIndex(x => x.StaffId);
            e.HasIndex(x => x.ResearchType);
            e.HasIndex(x => x.PublishedDate);
            e.HasIndex(x => new { x.StaffId, x.Title });

            e.Property(x => x.Title).HasMaxLength(255).IsRequired();
            e.Property(x => x.ResearchType).HasConversion<byte>();
            e.Property(x => x.Role).HasMaxLength(100);
            e.Property(x => x.Organization).HasMaxLength(150);
            e.Property(x => x.Description).HasMaxLength(500);
            e.Property(x => x.FileUrl).HasMaxLength(255).IsUnicode(false);
            e.Property(x => x.CreatedAt).HasColumnType("datetime2(7)");
        });
    }
}
