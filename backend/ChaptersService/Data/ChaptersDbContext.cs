using Microsoft.EntityFrameworkCore;
using ChaptersService.Entities;

namespace ChaptersService.Data;

public class ChaptersDbContext : DbContext
{
    public ChaptersDbContext(DbContextOptions<ChaptersDbContext> options) : base(options) { }

    public DbSet<Chapter> Chapters => Set<Chapter>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Chapter>(e =>
        {
            e.ToTable("Chapters");
            e.HasKey(x => x.Id);
            e.HasIndex(x => x.CourseId);
            e.HasIndex(x => x.Status);
            e.HasIndex(x => new { x.CourseId, x.ChapterNumber }).IsUnique();
            e.HasIndex(x => new { x.CourseId, x.SortOrder });

            e.Property(x => x.Title).HasMaxLength(200).IsRequired();
            e.Property(x => x.Summary).HasMaxLength(500);
            e.Property(x => x.Content).HasMaxLength(4000);
            e.Property(x => x.Status).HasConversion<byte>();
            e.Property(x => x.Note).HasMaxLength(500);
            e.Property(x => x.CreatedAt).HasColumnType("datetime2(7)");
        });
    }
}
