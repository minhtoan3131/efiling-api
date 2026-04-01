namespace EFiling.Api.Entities;

/// <summary>
/// Tài khoản người dùng.
/// </summary>
public class User
{
    public long Id { get; set; }

    /// <summary>Email đăng nhập, luôn lưu chữ thường và không trùng nhau.</summary>
    public string Email { get; set; } = string.Empty;

    /// <summary>Mật khẩu đã băm.</summary>
    public string PasswordHash { get; set; } = string.Empty;

    public string FullName { get; set; } = string.Empty;

    public UserRole Role { get; set; } = UserRole.Citizen;

    public DateTime CreatedAt { get; set; }
}