using System.ComponentModel.DataAnnotations;

namespace EFiling.Api.Dtos;

/// <summary>
/// Dữ liệu gửi lên khi đăng ký tài khoản công dân.
/// </summary>
public class RegisterRequest
{
    /// <summary>Email dùng để đăng nhập.</summary>
    [Required(ErrorMessage = "Email là bắt buộc.")]
    [EmailAddress(ErrorMessage = "Email không đúng định dạng.")]
    [StringLength(254, ErrorMessage = "Email tối đa 254 ký tự.")]
    public string Email { get; set; } = string.Empty;

    /// <summary>Mật khẩu, từ 8 đến 100 ký tự.</summary>
    [Required(ErrorMessage = "Mật khẩu là bắt buộc.")]
    [StringLength(100, MinimumLength = 8, ErrorMessage = "Mật khẩu phải từ 8 đến 100 ký tự.")]
    public string Password { get; set; } = string.Empty;

    /// <summary>Họ và tên.</summary>
    [Required(ErrorMessage = "Họ tên là bắt buộc.")]
    [StringLength(200, ErrorMessage = "Họ tên tối đa 200 ký tự.")]
    public string FullName { get; set; } = string.Empty;
}