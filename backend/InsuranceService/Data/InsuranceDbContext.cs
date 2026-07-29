using Microsoft.EntityFrameworkCore;
using InsuranceService.Entities;

namespace InsuranceService.Data;

public class InsuranceDbContext : DbContext
{
    public InsuranceDbContext(DbContextOptions<InsuranceDbContext> options) : base(options) { }

    public DbSet<InsuranceInfo> InsuranceInfos => Set<InsuranceInfo>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<InsuranceInfo>(e =>
        {
            e.ToTable("InsuranceInfos");
            e.HasKey(x => x.Id);
            e.HasIndex(x => x.StaffId);
            e.HasIndex(x => x.InsuranceNumber);
            e.HasIndex(x => new { x.StaffId, x.InsuranceType, x.InsuranceNumber });
            e.HasIndex(x => x.Status);
            e.HasIndex(x => x.EndDate);

            e.Property(x => x.InsuranceNumber).HasMaxLength(50).IsRequired().IsUnicode(false);
            e.Property(x => x.InsuranceType).HasConversion<byte>();
            e.Property(x => x.Provider).HasMaxLength(150);
            e.Property(x => x.SalaryBase).HasColumnType("decimal(18,2)");
            e.Property(x => x.Status).HasConversion<byte>();
            e.Property(x => x.CreatedAt).HasColumnType("datetime2(7)");
            e.Property(x => x.UpdatedAt).HasColumnType("datetime2(7)");
        });
    }
}
