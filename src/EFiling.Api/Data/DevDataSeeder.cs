using EFiling.Api.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace EFiling.Api.Data;

/// <summary>
/// Tạo tài khoản chuyên viên khi chạy ở môi trường Development, nếu chưa có.
/// </summary>
public class DevDataSeeder : IHostedService
{
    private readonly IServiceProvider _services;
    private readonly IConfiguration _configuration;

    public DevDataSeeder(IServiceProvider services, IConfiguration configuration)
    {
        _services = services;
        _configuration = configuration;
    }

    public async Task StartAsync(CancellationToken cancellationToken)
    {
        var email = _configuration["Seed:OfficerEmail"]?.Trim().ToLowerInvariant();
        var password = _configuration["Seed:OfficerPassword"];
        if (string.IsNullOrEmpty(email) || string.IsNullOrEmpty(password))
        {
            return;
        }

        await using var scope = _services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var hasher = scope.ServiceProvider.GetRequiredService<IPasswordHasher<User>>();

        if (await db.Users.AnyAsync(u => u.Email == email, cancellationToken))
        {
            return;
        }

        var officer = new User
        {
            Email = email,
            FullName = "Chuyên viên thử",
            Role = UserRole.Officer,
            CreatedAt = DateTime.UtcNow
        };
        officer.PasswordHash = hasher.HashPassword(officer, password);

        db.Users.Add(officer);
        await db.SaveChangesAsync(cancellationToken);
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}