using Microsoft.EntityFrameworkCore;
using QaService.Entities;

namespace QaService.Data;

public class QaDbContext(DbContextOptions<QaDbContext> options) : DbContext(options)
{
    public DbSet<QaItem> QaItems => Set<QaItem>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<QaItem>(e =>
        {
            e.ToTable("QaItems");
            e.HasKey(x => x.Id);
            e.HasIndex(x => x.AskerId);
            e.HasIndex(x => x.ResponderId);
            e.HasIndex(x => x.Category);
            e.HasIndex(x => x.Status);
            e.HasIndex(x => new { x.Status, x.IsFeatured, x.IsPublic });
            e.HasIndex(x => x.SortOrder);

            e.Property(x => x.Question).HasMaxLength(1000).IsRequired();
            e.Property(x => x.Answer).HasMaxLength(8000);
            e.Property(x => x.Category).HasConversion<byte>();
            e.Property(x => x.Status).HasConversion<byte>();
            e.Property(x => x.Tags).HasMaxLength(300);
            e.Property(x => x.Note).HasMaxLength(500);
            e.Property(x => x.CreatedAt).HasColumnType("datetime2(7)");
            e.Property(x => x.AnsweredAt).HasColumnType("datetime2(7)");
            e.Property(x => x.UpdatedAt).HasColumnType("datetime2(7)");
        });
    }
}
