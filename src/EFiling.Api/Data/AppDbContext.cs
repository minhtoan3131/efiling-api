using EFiling.Api.Entities;
using Microsoft.EntityFrameworkCore;

namespace EFiling.Api.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    {
    }

    public DbSet<TrademarkApplication> Applications => Set<TrademarkApplication>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<TrademarkApplication>(entity =>
        {
            entity.ToTable("Applications");
            entity.HasKey(a => a.Id);

            entity.Property(a => a.TrademarkName).HasMaxLength(200).IsRequired();
            entity.Property(a => a.Description).HasMaxLength(1000);
            entity.Property(a => a.NiceClasses).HasMaxLength(100).IsRequired();
            entity.Property(a => a.ApplicantName).HasMaxLength(200).IsRequired();
            entity.Property(a => a.ApplicantAddress).HasMaxLength(500).IsRequired();

            // Lưu enum dạng chuỗi ("Draft") thay vì số (0) để dễ đọc trong database.
            entity.Property(a => a.Status).HasConversion<string>().HasMaxLength(20);
            
            entity.HasIndex(a => a.Status);
        });
    }
}