using System.ComponentModel.DataAnnotations;

namespace EFiling.Api.Dtos;

/// <summary>
/// Nội dung ngân hàng gửi khi một khoản chuyển tiền đã vào tài khoản.
/// </summary>
public class BankWebhookRequest
{
    /// <summary>Mã giao dịch do ngân hàng cấp; mỗi giao dịch chỉ được ghi nhận một lần.</summary>
    [Required(ErrorMessage = "Mã giao dịch là bắt buộc.")]
    [StringLength(64, ErrorMessage = "Mã giao dịch tối đa 64 ký tự.")]
    public string TransactionId { get; set; } = string.Empty;

    /// <summary>Mã đối chiếu của khoản phí, tức số đơn.</summary>
    [Required(ErrorMessage = "Mã thanh toán là bắt buộc.")]
    [StringLength(20, ErrorMessage = "Mã thanh toán tối đa 20 ký tự.")]
    public string PaymentCode { get; set; } = string.Empty;

    /// <summary>Số tiền đã chuyển, tính bằng đồng.</summary>
    [Range(1, long.MaxValue, ErrorMessage = "Số tiền phải lớn hơn 0.")]
    public long Amount { get; set; }

    /// <summary>Thời điểm ngân hàng ghi nhận, có kèm múi giờ (ví dụ 2026-04-20T10:00:00Z).</summary>
    [Required(ErrorMessage = "Thời điểm thanh toán là bắt buộc.")]
    public DateTimeOffset? PaidAt { get; set; }
}