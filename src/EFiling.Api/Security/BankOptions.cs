using System.ComponentModel.DataAnnotations;

namespace EFiling.Api.Security;

/// <summary>
/// Cấu hình kết nối với ngân hàng, đọc từ mục "Bank" trong cấu hình ứng dụng.
/// </summary>
public class BankOptions
{
    public const string SectionName = "Bank";

    /// <summary>Khóa bí mật dùng chung với ngân hàng để ký webhook, tối thiểu 16 ký tự.</summary>
    [Required]
    [MinLength(16)]
    public string WebhookSecret { get; set; } = string.Empty;
}