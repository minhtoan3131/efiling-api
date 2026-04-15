using EFiling.Api.Data;
using EFiling.Api.Dtos;
using EFiling.Api.Entities;
using EFiling.Api.Exceptions;
using EFiling.Api.Security;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace EFiling.Api.Services;

/// <summary>
/// Nghiệp vụ tài khoản: đăng ký và đăng nhập.
/// </summary>
public class AuthService
{
    private readonly AppDbContext _db;
    private readonly IPasswordHasher<User> _passwordHasher;
    private readonly JwtTokenService _tokenService;
    private readonly AuditService _audit;

    public AuthService(
        AppDbContext db,
        IPasswordHasher<User> passwordHasher,
        JwtTokenService tokenService,
        AuditService audit)
    {
        _db = db;
        _passwordHasher = passwordHasher;
        _tokenService = tokenService;
        _audit = audit;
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
        await using var transaction = await _db.Database.BeginTransactionAsync();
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

        // Cần user.Id nên ghi nhật ký sau khi lưu người dùng, cùng transaction.
        _audit.Record(user.Id, AuditActions.UserRegistered, AuditEntityTypes.User, user.Id);
        await _db.SaveChangesAsync();
        await transaction.CommitAsync();

        return UserResponse.From(user);
    }

    /// <summary>Đăng nhập bằng email và mật khẩu, trả về JWT.</summary>
    public async Task<TokenResponse> LoginAsync(LoginRequest request)
    {
        var email = NormalizeEmail(request.Email);
        var user = await _db.Users.FirstOrDefaultAsync(u => u.Email == email);

        var verified = user is not null
                       && _passwordHasher.VerifyHashedPassword(user, user.PasswordHash, request.Password)
                           != PasswordVerificationResult.Failed;

        if (!verified)
        {
            _audit.Record(null, AuditActions.LoginFailed, AuditEntityTypes.User, user?.Id);
            await _db.SaveChangesAsync();
            throw new UnauthorizedException("Email hoặc mật khẩu không đúng.");
        }

        _audit.Record(user!.Id, AuditActions.LoginSucceeded, AuditEntityTypes.User, user.Id);
        await _db.SaveChangesAsync();

        var (token, expiresAt) = _tokenService.CreateToken(user);
        return new TokenResponse { AccessToken = token, ExpiresAt = expiresAt };
    }

    /// <summary>Email không phân biệt hoa thường nên luôn lưu và so sánh dạng chữ thường.</summary>
    private static string NormalizeEmail(string email) => email.Trim().ToLowerInvariant();

    private static ConflictException EmailTaken() => new("Email đã được đăng ký.");
}
