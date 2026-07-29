using Microsoft.EntityFrameworkCore;
using ContractsService.Entities;

namespace ContractsService.Data;

public class ContractsDbContext : DbContext
{
    public ContractsDbContext(DbContextOptions<ContractsDbContext> options) : base(options) { }

    public DbSet<Contract> Contracts => Set<Contract>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Contract>(e =>
        {
            e.ToTable("Contracts");
            e.HasKey(c => c.Id);
            e.HasIndex(c => c.ContractCode).IsUnique();
            e.HasIndex(c => c.TypeItemId);
            e.HasIndex(c => c.UserId);
            e.HasIndex(c => c.Status);
            e.HasIndex(c => c.EndDate);

            e.Property(c => c.ContractCode).HasMaxLength(50).IsRequired();
            e.Property(c => c.Salary).HasColumnType("decimal(18,2)");
            e.Property(c => c.Allowance).HasColumnType("decimal(18,2)");
            e.Property(c => c.Status).HasConversion<byte>();
            e.Property(c => c.Notes).HasMaxLength(255);
            e.Property(c => c.CreatedAt).HasColumnType("datetime2(7)");
            e.Property(c => c.UpdatedAt).HasColumnType("datetime2(7)");
        });
    }
}
