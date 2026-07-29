using ArticlesService.Entities;
using Microsoft.EntityFrameworkCore;

namespace ArticlesService.Data;

public class ArticlesDbContext(DbContextOptions<ArticlesDbContext> options) : DbContext(options)
{
    public DbSet<Article> Articles => Set<Article>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Article>(e =>
        {
            e.ToTable("Articles");
            e.HasKey(x => x.Id);
            e.HasIndex(x => x.AuthorId);
            e.HasIndex(x => x.Slug).IsUnique();
            e.HasIndex(x => x.Category);
            e.HasIndex(x => x.Status);
            e.HasIndex(x => x.PublishedAt);
            e.HasIndex(x => new { x.Status, x.IsFeatured });

            e.Property(x => x.Title).HasMaxLength(250).IsRequired();
            e.Property(x => x.Slug).HasMaxLength(280).IsRequired().IsUnicode(false);
            e.Property(x => x.Summary).HasMaxLength(500);
            e.Property(x => x.Content).HasMaxLength(16000).IsRequired();
            e.Property(x => x.Category).HasConversion<byte>();
            e.Property(x => x.Status).HasConversion<byte>();
            e.Property(x => x.CoverImageUrl).HasMaxLength(500).IsUnicode(false);
            e.Property(x => x.Tags).HasMaxLength(300);
            e.Property(x => x.CreatedAt).HasColumnType("datetime2(7)");
            e.Property(x => x.UpdatedAt).HasColumnType("datetime2(7)");
            e.Property(x => x.PublishedAt).HasColumnType("datetime2(7)");
        });
    }
}
