namespace EFiling.Api.Entities;

/// <summary>
/// Khoản phí phải nộp cho một đơn.
/// </summary>
public class Payment
{
    public long Id { get; set; }

    public long ApplicationId { get; set; }

    public TrademarkApplication Application { get; set; } = null!;

    /// <summary>Số tiền, tính bằng đồng.</summary>
    public long Amount { get; set; }

    /// <summary>Mã đối chiếu khi chuyển khoản; bằng số đơn.</summary>
    public string PaymentCode { get; set; } = string.Empty;

    /// <summary>Nội dung mã QR chuyển khoản.</summary>
    public string QrContent { get; set; } = string.Empty;

    public PaymentStatus Status { get; set; } = PaymentStatus.Pending;

    /// <summary>Mã giao dịch do ngân hàng cấp; null khi chưa thanh toán.</summary>
    public string? BankTransactionId { get; set; }

    public DateTime CreatedAt { get; set; }

    /// <summary>Thời điểm ngân hàng ghi nhận thanh toán (UTC); null khi chưa thanh toán.</summary>
    public DateTime? PaidAt { get; set; }
}