using System.ComponentModel.DataAnnotations;

namespace EFiling.Api.Signing;

/// <summary>
/// Cấu hình chứng thư dùng để ký số, đọc từ mục "Signing" trong cấu hình ứng dụng.
/// </summary>
public class SigningOptions
{
    public const string SectionName = "Signing";

    /// <summary>Đường dẫn file PFX; đường dẫn tương đối tính từ thư mục gốc của ứng dụng.</summary>
    [Required]
    public string CertificatePath { get; set; } = string.Empty;

    [Required]
    [MinLength(8)]
    public string CertificatePassword { get; set; } = string.Empty;
}