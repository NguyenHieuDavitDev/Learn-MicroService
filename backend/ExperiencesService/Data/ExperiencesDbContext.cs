using Microsoft.EntityFrameworkCore;
using ExperiencesService.Entities;

namespace ExperiencesService.Data;

public class ExperiencesDbContext : DbContext
{
    public ExperiencesDbContext(DbContextOptions<ExperiencesDbContext> options) : base(options) { }

    public DbSet<Experience> Experiences => Set<Experience>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Experience>(e =>
        {
            e.ToTable("Experiences");
            e.HasKey(x => x.Id);
            e.HasIndex(x => x.StaffId);
            e.HasIndex(x => x.StartDate);
            e.HasIndex(x => new { x.StaffId, x.Workplace, x.StartDate });

            e.Property(x => x.Workplace).HasMaxLength(150).IsRequired();
            e.Property(x => x.Position).HasMaxLength(100).IsRequired();
            e.Property(x => x.IcuExperienceYears).HasColumnName("ICUExperienceYears");
            e.Property(x => x.Description).HasMaxLength(500);
            e.Property(x => x.CreatedAt).HasColumnType("datetime2(7)");
        });
    }
}
