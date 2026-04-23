using System.ComponentModel.DataAnnotations;

namespace EFiling.Api.Dtos;

/// <summary>
/// Tùy chọn khi giả lập ngân hàng báo thanh toán; để trống cả hai thì ngân hàng báo đủ phí.
/// </summary>
public class SimulatedPaymentRequest
{
    /// <summary>Mã giao dịch; bỏ trống thì dùng "SIM-" kèm id đơn, nên gọi hai lần sẽ thành gọi lặp.</summary>
    [StringLength(64, ErrorMessage = "Mã giao dịch tối đa 64 ký tự.")]
    public string? TransactionId { get; set; }

    /// <summary>Số tiền báo về; bỏ trống thì đúng bằng khoản phí. Đặt số khác để thử trường hợp sai số tiền.</summary>
    [Range(1, long.MaxValue, ErrorMessage = "Số tiền phải lớn hơn 0.")]
    public long? Amount { get; set; }
}