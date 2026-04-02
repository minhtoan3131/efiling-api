using EFiling.Api.Entities;

namespace EFiling.Api.Dtos;

/// <summary>
/// Thông tin tài khoản trả về cho client (không có mật khẩu).
/// </summary>
public class UserResponse
{
    public long Id { get; set; }

    public string Email { get; set; } = string.Empty;

    public string FullName { get; set; } = string.Empty;

    public UserRole Role { get; set; }

    public DateTime CreatedAt { get; set; }

    /// <summary>Chuyển entity thành dữ liệu trả về.</summary>
    public static UserResponse From(User user) => new()
    {
        Id = user.Id,
        Email = user.Email,
        FullName = user.FullName,
        Role = user.Role,
        CreatedAt = user.CreatedAt
    };
}