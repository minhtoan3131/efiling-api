namespace EFiling.Api.Dtos;

/// <summary>
/// Dữ liệu gửi lên khi tạo hoặc sửa đơn đăng ký nhãn hiệu.
/// </summary>
public class ApplicationRequest
{
    /// <summary>Tên nhãn hiệu cần đăng ký.</summary>
    public string TrademarkName { get; set; } = string.Empty;

    /// <summary>Mô tả nhãn hiệu (màu sắc, ý nghĩa...).</summary>
    public string? Description { get; set; }

    /// <summary>Các nhóm Nice (từ 1 đến 45), cách nhau bằng dấu phẩy, ví dụ "9,35".</summary>
    public string NiceClasses { get; set; } = string.Empty;

    /// <summary>Tên chủ đơn.</summary>
    public string ApplicantName { get; set; } = string.Empty;

    /// <summary>Địa chỉ chủ đơn.</summary>
    public string ApplicantAddress { get; set; } = string.Empty;
}