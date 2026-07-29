using UserProfilesService.Entities;
using Microsoft.EntityFrameworkCore;

namespace UserProfilesService.Data;

public class UserProfilesDbContext : DbContext
{
    public UserProfilesDbContext(DbContextOptions<UserProfilesDbContext> options) : base(options) { }

    public DbSet<UserProfile> UserProfiles => Set<UserProfile>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<UserProfile>(e =>
        {
            e.ToTable("UserProfiles");
            e.HasKey(p => p.Id);

            e.Property(p => p.FullName).HasMaxLength(150).IsRequired();
            e.Property(p => p.DateOfBirth).HasColumnType("date");
            e.Property(p => p.Gender).HasColumnType("tinyint");
            e.Property(p => p.IdentityNumber).HasMaxLength(20).IsUnicode(false);
            e.Property(p => p.IdentityIssuedDate).HasColumnType("date");
            e.Property(p => p.IdentityIssuedPlace).HasMaxLength(150);
            e.Property(p => p.PhoneNumber).HasMaxLength(20).IsUnicode(false);
            e.Property(p => p.Email).HasMaxLength(100).IsUnicode(false);
            e.Property(p => p.Address).HasMaxLength(255);
            e.Property(p => p.ProvinceCode).HasMaxLength(20).IsUnicode(false);
            e.Property(p => p.WardCode).HasMaxLength(20).IsUnicode(false);
            e.Property(p => p.Nationality).HasMaxLength(50);
            e.Property(p => p.Ethnicity).HasMaxLength(50);
            e.Property(p => p.Religion).HasMaxLength(50);
            e.Property(p => p.MaritalStatus).HasColumnType("tinyint");
            e.Property(p => p.AvatarUrl).HasMaxLength(255).IsUnicode(false);
            e.Property(p => p.CvLayoutJson).HasMaxLength(500);
            e.Property(p => p.CvContentJson).HasMaxLength(4000);
            e.Property(p => p.CreatedAt).HasColumnType("datetime2(7)");
            e.Property(p => p.UpdatedAt).HasColumnType("datetime2(7)");

            e.HasIndex(p => p.UserId).IsUnique();
            e.HasIndex(p => p.IdentityNumber)
                .IsUnique()
                .HasFilter("[IdentityNumber] IS NOT NULL");
            e.HasIndex(p => p.Email);
        });
    }
}
