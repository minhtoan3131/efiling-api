namespace EFiling.Api.Entities;

/// <summary>
/// Đơn đăng ký nhãn hiệu.
/// </summary>
public class TrademarkApplication
{
    public long Id { get; set; }

    /// <summary>Tên nhãn hiệu cần đăng ký.</summary>
    public string TrademarkName { get; set; } = string.Empty;

    /// <summary>Mô tả nhãn hiệu (màu sắc, ý nghĩa...).</summary>
    public string? Description { get; set; }

    /// <summary>Các nhóm sản phẩm/dịch vụ theo Bảng phân loại Nice, ví dụ "9,35".</summary>
    public string NiceClasses { get; set; } = string.Empty;

    public string ApplicantName { get; set; } = string.Empty;

    public string ApplicantAddress { get; set; } = string.Empty;

    /// <summary>Id người dùng (công dân) đã tạo đơn.</summary>
    public long OwnerId { get; set; }

    /// <summary>Số đơn dạng "4-2026-00001"; null cho đến khi đơn được nộp.</summary>
    public string? ApplicationNumber { get; set; }

    /// <summary>Thời điểm nộp đơn (UTC); null khi chưa nộp.</summary>
    public DateTime? SubmittedAt { get; set; }

    public ApplicationStatus Status { get; set; } = ApplicationStatus.Draft;

    /// <summary>Tăng mỗi lần đơn bị sửa hoặc đổi trạng thái; dùng để phát hiện hai người cùng sửa một đơn.</summary>
    public int Version { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime? UpdatedAt { get; set; }
}