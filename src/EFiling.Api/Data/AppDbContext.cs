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

    public DbSet<ApplicationCounter> ApplicationCounters => Set<ApplicationCounter>();

    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();
    
    public DbSet<Payment> Payments => Set<Payment>();
    
    public DbSet<Decision> Decisions => Set<Decision>();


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

            // EF thêm "AND Version = giá trị cũ" vào UPDATE/DELETE; không dòng nào khớp thì ném DbUpdateConcurrencyException.
            entity.Property(a => a.Version).IsConcurrencyToken();

            entity.Property(a => a.ApplicationNumber).HasMaxLength(20);

            // Đơn nháp chưa có số (null); MySQL cho phép nhiều dòng null trong chỉ mục duy nhất.
            entity.HasIndex(a => a.ApplicationNumber).IsUnique();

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

        modelBuilder.Entity<ApplicationCounter>(entity =>
        {
            entity.ToTable("ApplicationCounters");
            entity.HasKey(c => c.Year);

            // Năm do code đặt, không để database tự tăng.
            entity.Property(c => c.Year).ValueGeneratedNever();
        });

        modelBuilder.Entity<AuditLog>(entity =>
        {
            entity.ToTable("AuditLogs");
            entity.HasKey(l => l.Id);

            entity.Property(l => l.Action).HasMaxLength(50).IsRequired();
            entity.Property(l => l.EntityType).HasMaxLength(50).IsRequired();
            entity.Property(l => l.Detail).HasMaxLength(500);

            // Không đặt khóa ngoại: nhật ký phải còn nguyên dù đối tượng bị xóa.
            entity.HasIndex(l => new { l.EntityType, l.EntityId });
            entity.HasIndex(l => l.CreatedAt);
        });

        modelBuilder.Entity<Payment>(entity =>
        {
            entity.ToTable("Payments");
            entity.HasKey(p => p.Id);

            entity.Property(p => p.PaymentCode).HasMaxLength(20).IsRequired();
            entity.Property(p => p.QrContent).HasMaxLength(512).IsRequired();
            entity.Property(p => p.Status).HasConversion<string>().HasMaxLength(20);
            entity.Property(p => p.BankTransactionId).HasMaxLength(64);

            // Xóa đơn (chỉ đơn nháp, chưa có khoản phí) thì khoản phí đi theo.
            entity.HasOne(p => p.Application)
                .WithMany()
                .HasForeignKey(p => p.ApplicationId)
                .OnDelete(DeleteBehavior.Cascade);

            // Mỗi đơn chỉ có một khoản phí.
            entity.HasIndex(p => p.ApplicationId).IsUnique();
            entity.HasIndex(p => p.PaymentCode).IsUnique();

            // Một mã giao dịch ngân hàng chỉ được ghi nhận một lần; MySQL cho phép nhiều dòng null.
            entity.HasIndex(p => p.BankTransactionId).IsUnique();
        });

        modelBuilder.Entity<Decision>(entity =>
        {
            entity.ToTable("Decisions");
            entity.HasKey(d => d.Id);

            entity.Property(d => d.DecisionNumber).HasMaxLength(30).IsRequired();

            entity.Property(d => d.PdfContent).HasColumnType("longblob").IsRequired();
            entity.Property(d => d.FileHash).HasMaxLength(64).IsRequired();
            entity.Property(d => d.Signature).HasMaxLength(512).IsRequired();
            entity.Property(d => d.CertificateThumbprint).HasMaxLength(64).IsRequired();
            entity.Property(d => d.Certificate).HasMaxLength(4000).IsRequired();

            // Cascade: test dọn dữ liệu bằng cách xóa thẳng bảng Applications; qua API không xóa được đơn đã cấp.
            entity.HasOne(d => d.Application)
                .WithMany()
                .HasForeignKey(d => d.ApplicationId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasIndex(d => d.ApplicationId).IsUnique();
            entity.HasIndex(d => d.DecisionNumber).IsUnique();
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
