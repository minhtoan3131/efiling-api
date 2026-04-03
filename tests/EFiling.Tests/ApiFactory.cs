using EFiling.Api.Data;
using EFiling.Api.Entities;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;

namespace EFiling.Tests;

public class ApiFactory : WebApplicationFactory<Program>, IAsyncLifetime
{

    private const string DefaultConnection =
        "Server=localhost;Port=3307;Database=efiling_test;User Id=root;Password=root_dev_password;";

    private readonly string _connectionString;

    public ApiFactory()
    {
        _connectionString = Environment.GetEnvironmentVariable("EFILING_TEST_CONNECTION") ?? DefaultConnection;

        // Cấu hình đọc từ biến môi trường được ưu tiên hơn appsettings,
        // nên ứng dụng sẽ dùng database kiểm thử thay vì database phát triển.
        Environment.SetEnvironmentVariable("ConnectionStrings__Default", _connectionString);
    }

    public async Task InitializeAsync()
    {
        await using var db = CreateDbContext();
        await db.Database.EnsureDeletedAsync();
        await db.Database.MigrateAsync();
    }

    async Task IAsyncLifetime.DisposeAsync()
    {
        await using var db = CreateDbContext();
        await db.Database.EnsureDeletedAsync();
    }

    /// <summary>Xóa toàn bộ đơn để mỗi bài kiểm thử bắt đầu từ bảng trống.</summary>
    public async Task ClearApplicationsAsync()
    {
        await using var db = CreateDbContext();
        await db.Applications.ExecuteDeleteAsync();
    }

    /// <summary>Đổi trạng thái đơn trực tiếp trong database để dựng tình huống kiểm thử.</summary>
    public async Task SetStatusAsync(long id, ApplicationStatus status)
    {
        await using var db = CreateDbContext();
        var entity = await db.Applications.FindAsync(id) ?? throw new InvalidOperationException($"Không có đơn {id}.");
        entity.Status = status;
        await db.SaveChangesAsync();
    }

    /// <summary>Tìm người dùng theo email để kiểm tra dữ liệu thực tế trong database.</summary>
    public async Task<User?> FindUserAsync(string email)
    {
        await using var db = CreateDbContext();
        return await db.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Email == email);
    }

    private AppDbContext CreateDbContext()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseMySQL(_connectionString)
            .Options;
        return new AppDbContext(options);
    }
}
