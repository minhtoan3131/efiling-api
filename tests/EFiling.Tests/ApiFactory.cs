using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using EFiling.Api.Data;
using EFiling.Api.Dtos;
using EFiling.Api.Entities;
using EFiling.Api.Payments;
using EFiling.Api.Security;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using EFiling.Api.Services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using System.Data.Common;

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

    public async Task ClearAuditLogsAsync()
    {
        await using var db = CreateDbContext();
        await db.AuditLogs.ExecuteDeleteAsync();
    }

    public async Task<List<AuditLog>> GetAuditLogsAsync()
    {
        await using var db = CreateDbContext();
        return await db.AuditLogs.AsNoTracking().OrderBy(l => l.Id).ToListAsync();
    }

    /// <summary>Xóa bộ đếm để số đơn bắt đầu lại từ 00001.</summary>
    public async Task ClearCountersAsync()
    {
        await using var db = CreateDbContext();
        await db.ApplicationCounters.ExecuteDeleteAsync();
    }

    /// <summary>Cấp một số đơn cho năm chỉ định.</summary>
    public async Task<string> GenerateNumberAsync(int year)
    {
        await using var scope = Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var generator = scope.ServiceProvider.GetRequiredService<ApplicationNumberGenerator>();

        await generator.EnsureCounterAsync(year);
        await using var transaction = await db.Database.BeginTransactionAsync();
        var number = await generator.NextAsync(year);
        await transaction.CommitAsync();
        return number;
    }
    
    /// <summary>Đổi trạng thái đơn trực tiếp trong database để dựng tình huống kiểm thử.</summary>
    public async Task SetStatusAsync(long id, ApplicationStatus status)
    {
        await using var db = CreateDbContext();
        var entity = await db.Applications.FindAsync(id) ?? throw new InvalidOperationException($"Không có đơn {id}.");
        entity.Status = status;
        await db.SaveChangesAsync();
    }

    /// <summary>Tạo client đã đăng nhập bằng một tài khoản mới, mặc định là công dân.</summary>
    public async Task<HttpClient> CreateAuthenticatedClientAsync(UserRole role = UserRole.Citizen)
    {
        const string password = "MatKhau123";
        var client = CreateClient();
        var email = $"user-{Guid.NewGuid():N}@example.com";

        var register = await client.PostAsJsonAsync("/api/auth/register",
            new RegisterRequest { Email = email, Password = password, FullName = "Người dùng thử" });
        register.EnsureSuccessStatusCode();

        // Đăng ký luôn ra công dân; muốn vai trò khác thì đổi trực tiếp trong database, rồi mới đăng nhập.
        if (role != UserRole.Citizen)
        {
            await using var db = CreateDbContext();
            var user = await db.Users.SingleAsync(u => u.Email == email);
            user.Role = role;
            await db.SaveChangesAsync();
        }

        var login = await client.PostAsJsonAsync("/api/auth/login",
            new LoginRequest { Email = email, Password = password });
        login.EnsureSuccessStatusCode();
        var token = (await login.Content.ReadFromJsonAsync<TokenResponse>())!;

        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token.AccessToken);
        return client;
    }

    /// <summary>Tìm đơn theo id (không qua API) để kiểm tra dữ liệu thực tế trong database.</summary>
    public async Task<TrademarkApplication?> FindApplicationAsync(long id)
    {
        await using var db = CreateDbContext();
        return await db.Applications.AsNoTracking().FirstOrDefaultAsync(a => a.Id == id);
    }
    
    /// <summary>Cấu hình thu phí mà ứng dụng đang dùng.</summary>
    public PaymentOptions PaymentSettings => Services.GetRequiredService<IOptions<PaymentOptions>>().Value;
    
    /// <summary>Cấu hình ngân hàng mà ứng dụng đang dùng.</summary>
    public BankOptions BankSettings => Services.GetRequiredService<IOptions<BankOptions>>().Value;

    /// <summary>Dựng request webhook với nội dung và chữ ký cho trước (chữ ký có thể sai hoặc thiếu).</summary>
    public static HttpRequestMessage BuildWebhookRequest(byte[] body, string? signature)
    {
        var request = new HttpRequestMessage(HttpMethod.Post, "/api/webhooks/bank")
        {
            Content = new ByteArrayContent(body)
        };
        request.Content.Headers.ContentType = new MediaTypeHeaderValue("application/json");
        if (signature is not null)
        {
            request.Headers.Add(WebhookSignature.HeaderName, signature);
        }

        return request;
    }

    /// <summary>Nội dung webhook dạng byte, như ngân hàng sẽ gửi.</summary>
    public static byte[] WebhookBody(string paymentCode, long amount, string transactionId)
    {
        var json = JsonSerializer.Serialize(new
        {
            transactionId,
            paymentCode,
            amount,
            paidAt = DateTimeOffset.UtcNow
        });
        return Encoding.UTF8.GetBytes(json);
    }

    /// <summary>Dựng request webhook có chữ ký hợp lệ.</summary>
    public HttpRequestMessage CreateWebhookRequest(string paymentCode, long amount, string transactionId)
    {
        var body = WebhookBody(paymentCode, amount, transactionId);
        return BuildWebhookRequest(body, WebhookSignature.Compute(body, BankSettings.WebhookSecret));
    }
    

    /// <summary>Tìm khoản phí của một đơn (không qua API); null nếu đơn chưa có khoản phí.</summary>
    public async Task<Payment?> FindPaymentAsync(long applicationId)
    {
        await using var db = CreateDbContext();
        return await db.Payments.AsNoTracking().FirstOrDefaultAsync(p => p.ApplicationId == applicationId);
    }

    /// <summary>Tìm quyết định của một đơn (không qua API); null nếu đơn chưa có quyết định.</summary>
    public async Task<Decision?> FindDecisionAsync(long applicationId)
    {
        await using var db = CreateDbContext();
        return await db.Decisions.AsNoTracking().FirstOrDefaultAsync(d => d.ApplicationId == applicationId);
    }

    /// <summary>Sửa trực tiếp quyết định trong database để giả lập dữ liệu bị can thiệp.</summary>
    public async Task UpdateDecisionAsync(long applicationId, Action<Decision> change)
    {
        await using var db = CreateDbContext();
        var decision = await db.Decisions.SingleAsync(d => d.ApplicationId == applicationId);
        change(decision);
        await db.SaveChangesAsync();
    }

    public async Task<int> CountDecisionsAsync()
    {
        await using var db = CreateDbContext();
        return await db.Decisions.CountAsync();
    }

    public async Task<int> CountPaymentsAsync()
    {
        await using var db = CreateDbContext();
        return await db.Payments.CountAsync();
    }
    
    public async Task<List<StatusHistory>> GetHistoryEntriesAsync(long applicationId)
    {
        await using var db = CreateDbContext();
        return await db.StatusHistories.AsNoTracking()
            .Where(h => h.ApplicationId == applicationId)
            .OrderBy(h => h.Id)
            .ToListAsync();
    }
    
    public async Task<int> CountHistoryAsync(long applicationId)
    {
        await using var db = CreateDbContext();
        return await db.StatusHistories.CountAsync(h => h.ApplicationId == applicationId);
    }


    /// <summary>Tìm người dùng theo email để kiểm tra dữ liệu thực tế trong database.</summary>
    public async Task<User?> FindUserAsync(string email)
    {
        await using var db = CreateDbContext();
        return await db.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Email == email);
    }
    
    /// <summary>Chuỗi kết nối tới một database khác trên cùng máy chủ MySQL kiểm thử.</summary>
    public string ConnectionStringFor(string database) =>
        new DbConnectionStringBuilder { ConnectionString = _connectionString, ["Database"] = database }.ToString();

    public AppDbContext CreateDbContext()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseMySQL(_connectionString)
            .Options;
        return new AppDbContext(options);
    }
}
