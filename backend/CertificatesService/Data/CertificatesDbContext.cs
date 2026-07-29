using Microsoft.EntityFrameworkCore;
using CertificatesService.Entities;

namespace CertificatesService.Data;

public class CertificatesDbContext : DbContext
{
    public CertificatesDbContext(DbContextOptions<CertificatesDbContext> options) : base(options) { }

    public DbSet<Certificate> Certificates => Set<Certificate>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Certificate>(e =>
        {
            e.ToTable("Certificates");
            e.HasKey(x => x.Id);
            e.HasIndex(x => x.StaffId);
            e.HasIndex(x => x.CertificateNumber);
            e.HasIndex(x => new { x.StaffId, x.CertificateType, x.CertificateNumber });
            e.HasIndex(x => x.ExpiryDate);

            e.Property(x => x.CertificateName).HasMaxLength(150).IsRequired();
            e.Property(x => x.CertificateNumber).HasMaxLength(50).IsRequired().IsUnicode(false);
            e.Property(x => x.CertificateType).HasConversion<byte>();
            e.Property(x => x.IssuedBy).HasMaxLength(150);
            e.Property(x => x.FileUrl).HasMaxLength(255).IsUnicode(false);
            e.Property(x => x.CreatedAt).HasColumnType("datetime2(7)");
        });
    }
}
