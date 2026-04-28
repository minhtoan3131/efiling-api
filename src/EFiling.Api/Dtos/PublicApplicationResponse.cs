using EFiling.Api.Entities;

namespace EFiling.Api.Dtos;

/// <summary>
/// Thông tin đơn công bố cho người tra cứu không đăng nhập. Không có chủ đơn, địa chỉ và lý do từ chối.
/// </summary>
public class PublicApplicationResponse
{
    public string ApplicationNumber { get; set; } = string.Empty;

    public string TrademarkName { get; set; } = string.Empty;

    public string NiceClasses { get; set; } = string.Empty;

    public ApplicationStatus Status { get; set; }

    public DateTime? SubmittedAt { get; set; }

    /// <summary>Số quyết định; null khi đơn chưa được cấp.</summary>
    public string? DecisionNumber { get; set; }

    public DateTime? DecisionSignedAt { get; set; }
}