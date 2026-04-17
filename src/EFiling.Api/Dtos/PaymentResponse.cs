using EFiling.Api.Entities;

namespace EFiling.Api.Dtos;

/// <summary>
/// Thông tin khoản phí của một đơn trả về cho client.
/// </summary>
public class PaymentResponse
{
    /// <summary>Số tiền, tính bằng đồng.</summary>
    public long Amount { get; set; }

    /// <summary>Mã đối chiếu khi chuyển khoản; bằng số đơn.</summary>
    public string PaymentCode { get; set; } = string.Empty;

    public PaymentStatus Status { get; set; }

    /// <summary>Nội dung để tạo mã QR chuyển khoản.</summary>
    public string QrContent { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; }

    /// <summary>Thời điểm thanh toán; null khi chưa thanh toán.</summary>
    public DateTime? PaidAt { get; set; }

    public static PaymentResponse From(Payment payment) => new()
    {
        Amount = payment.Amount,
        PaymentCode = payment.PaymentCode,
        Status = payment.Status,
        QrContent = payment.QrContent,
        CreatedAt = payment.CreatedAt,
        PaidAt = payment.PaidAt
    };
}