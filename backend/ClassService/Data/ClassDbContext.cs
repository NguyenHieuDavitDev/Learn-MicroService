using Microsoft.EntityFrameworkCore;
using ClassService.Models;

namespace ClassService.Data;

public class ClassDbContext : DbContext
{
    public ClassDbContext(DbContextOptions<ClassDbContext> options) : base(options) { }

    public DbSet<ClassRoom> ClassRooms => Set<ClassRoom>();
    public DbSet<ClassEnrollment> ClassEnrollments => Set<ClassEnrollment>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<ClassRoom>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.HasIndex(e => e.ClassCode).IsUnique();
            entity.Property(e => e.ClassCode).HasMaxLength(20).IsRequired();
            entity.Property(e => e.Name).HasMaxLength(100).IsRequired();
            entity.Property(e => e.Description).HasMaxLength(500);
            entity.Property(e => e.Department).HasMaxLength(100);
        });

        modelBuilder.Entity<ClassEnrollment>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.HasIndex(e => new { e.ClassRoomId, e.StudentId }).IsUnique();
            entity.HasOne(e => e.ClassRoom)
                .WithMany(c => c.Enrollments)
                .HasForeignKey(e => e.ClassRoomId)
                .OnDelete(DeleteBehavior.Cascade);
        });
    }
}
