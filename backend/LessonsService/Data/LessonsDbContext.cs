using LessonsService.Entities;
using Microsoft.EntityFrameworkCore;

namespace LessonsService.Data;

public class LessonsDbContext(DbContextOptions<LessonsDbContext> options) : DbContext(options)
{
    public DbSet<Lesson> Lessons => Set<Lesson>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Lesson>(e =>
        {
            e.ToTable("Lessons");
            e.HasKey(x => x.Id);
            e.HasIndex(x => x.ChapterId);
            e.HasIndex(x => x.Status);
            e.HasIndex(x => new { x.ChapterId, x.LessonNumber }).IsUnique();
            e.HasIndex(x => new { x.ChapterId, x.SortOrder });
            e.Property(x => x.Title).HasMaxLength(200).IsRequired();
            e.Property(x => x.Summary).HasMaxLength(500);
            e.Property(x => x.Content).HasMaxLength(8000);
            e.Property(x => x.VideoUrl).HasMaxLength(500).IsUnicode(false);
            e.Property(x => x.MaterialUrl).HasMaxLength(500).IsUnicode(false);
            e.Property(x => x.Status).HasConversion<byte>();
            e.Property(x => x.Note).HasMaxLength(500);
            e.Property(x => x.CreatedAt).HasColumnType("datetime2(7)");
        });
    }
}
