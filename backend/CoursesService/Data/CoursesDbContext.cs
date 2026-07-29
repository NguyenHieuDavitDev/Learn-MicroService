using Microsoft.EntityFrameworkCore;
using CoursesService.Entities;

namespace CoursesService.Data;

public class CoursesDbContext : DbContext
{
    public CoursesDbContext(DbContextOptions<CoursesDbContext> options) : base(options) { }

    public DbSet<Course> Courses => Set<Course>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Course>(e =>
        {
            e.ToTable("Courses");
            e.HasKey(x => x.Id);
            e.HasIndex(x => x.StaffId);
            e.HasIndex(x => x.CourseType);
            e.HasIndex(x => x.Status);
            e.HasIndex(x => new { x.StaffId, x.StartDate });

            e.Property(x => x.CourseName).HasMaxLength(200).IsRequired();
            e.Property(x => x.CourseType).HasConversion<byte>();
            e.Property(x => x.TrainingProvider).HasMaxLength(200);
            e.Property(x => x.Location).HasMaxLength(200);
            e.Property(x => x.Cost).HasColumnType("decimal(18,2)");
            e.Property(x => x.FundingSource).HasMaxLength(150);
            e.Property(x => x.Result).HasMaxLength(100);
            e.Property(x => x.Status).HasConversion<byte>();
            e.Property(x => x.Note).HasMaxLength(500);
            e.Property(x => x.CreatedAt).HasColumnType("datetime2(7)");
        });
    }
}
