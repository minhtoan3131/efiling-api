using EFiling.Api.Data;
using EFiling.Api.Dtos;
using EFiling.Api.Entities;
using EFiling.Api.Exceptions;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace EFiling.Api.Services;

/// <summary>
/// Nghiệp vụ tài khoản: đăng ký.
/// </summary>
public class AuthService
{
    private readonly AppDbContext _db;
    private readonly IPasswordHasher<User> _passwordHasher;

    public AuthService(AppDbContext db, IPasswordHasher<User> passwordHasher)
    {
        _db = db;
        _passwordHasher = passwordHasher;
    }

    /// <summary>Đăng ký tài khoản mới. Tài khoản đăng ký luôn có vai trò Citizen.</summary>
    public async Task<UserResponse> RegisterAsync(RegisterRequest request)
    {
        var email = NormalizeEmail(request.Email);

        if (await _db.Users.AnyAsync(u => u.Email == email))
        {
            throw EmailTaken();
        }

        var user = new User
        {
            Email = email,
            FullName = request.FullName.Trim(),
            Role = UserRole.Citizen,
            CreatedAt = DateTime.UtcNow
        };
        user.PasswordHash = _passwordHasher.HashPassword(user, request.Password);

        _db.Users.Add(user);
        try
        {
            await _db.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            // Hai yêu cầu cùng đăng ký một email cùng lúc: cả hai đều qua bước kiểm tra
            // ở trên, nhưng chỉ một yêu cầu thắng ở chỉ mục duy nhất của database.
            if (await _db.Users.AnyAsync(u => u.Email == email))
            {
                throw EmailTaken();
            }

            throw;
        }

        return UserResponse.From(user);
    }

    /// <summary>Email không phân biệt hoa thường nên luôn lưu và so sánh dạng chữ thường.</summary>
    private static string NormalizeEmail(string email) => email.Trim().ToLowerInvariant();

    private static ConflictException EmailTaken() => new("Email đã được đăng ký.");
}