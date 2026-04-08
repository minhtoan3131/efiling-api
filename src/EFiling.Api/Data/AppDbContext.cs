using EFiling.Api.Entities;
using Microsoft.EntityFrameworkCore;

namespace EFiling.Api.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    {
    }

    public DbSet<TrademarkApplication> Applications => Set<TrademarkApplication>();

    public DbSet<User> Users => Set<User>();

    public DbSet<StatusHistory> StatusHistories => Set<StatusHistory>();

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

            // Mỗi đơn thuộc về một người dùng; không cho xóa người dùng khi họ còn đơn.
            entity.HasOne<User>()
                .WithMany()
                .HasForeignKey(a => a.OwnerId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<StatusHistory>(entity =>
        {
            entity.ToTable("StatusHistories");
            entity.HasKey(h => h.Id);

            entity.Property(h => h.FromStatus).HasConversion<string>().HasMaxLength(20);
            entity.Property(h => h.ToStatus).HasConversion<string>().HasMaxLength(20);
            entity.Property(h => h.Note).HasMaxLength(500);

            // Xóa đơn (chỉ đơn nháp) thì xóa luôn lịch sử của nó.
            entity.HasOne(h => h.Application)
                .WithMany()
                .HasForeignKey(h => h.ApplicationId)
                .OnDelete(DeleteBehavior.Cascade);

            // ActorId có thể null (hệ thống thực hiện) nên không đặt khóa ngoại.
            entity.HasIndex(h => new { h.ApplicationId, h.CreatedAt });
        });

        modelBuilder.Entity<User>(entity =>
        {
            entity.ToTable("Users");
            entity.HasKey(u => u.Id);

            entity.Property(u => u.Email).HasMaxLength(254).IsRequired();
            entity.Property(u => u.PasswordHash).HasMaxLength(500).IsRequired();
            entity.Property(u => u.FullName).HasMaxLength(200).IsRequired();

            // Lưu enum dạng chuỗi ("Citizen") để dễ đọc trong database.
            entity.Property(u => u.Role).HasConversion<string>().HasMaxLength(20);

            // Mỗi email chỉ có một tài khoản.
            entity.HasIndex(u => u.Email).IsUnique();
        });
    }
}
