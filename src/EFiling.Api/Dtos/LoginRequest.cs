using System.ComponentModel.DataAnnotations;

namespace EFiling.Api.Dtos;

/// <summary>
/// Dữ liệu gửi lên khi đăng nhập.
/// </summary>
public class LoginRequest
{
    [Required(ErrorMessage = "Email là bắt buộc.")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Mật khẩu là bắt buộc.")]
    public string Password { get; set; } = string.Empty;
}