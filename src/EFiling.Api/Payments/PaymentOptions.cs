using System.ComponentModel.DataAnnotations;

namespace EFiling.Api.Payments;

/// <summary>
/// Cấu hình thu phí, đọc từ mục "Payment" trong cấu hình ứng dụng.
/// </summary>
public class PaymentOptions
{
    public const string SectionName = "Payment";

    /// <summary>Phí cho mỗi đơn, tính bằng đồng.</summary>
    [Range(1, long.MaxValue)]
    public long Fee { get; set; }

    /// <summary>Mã ngân hàng thụ hưởng (6 chữ số).</summary>
    [Required]
    [RegularExpression(@"^\d{6}$")]
    public string BankBin { get; set; } = string.Empty;

    /// <summary>Số tài khoản thụ hưởng.</summary>
    [Required]
    [RegularExpression(@"^\d{6,19}$")]
    public string AccountNumber { get; set; } = string.Empty;
}