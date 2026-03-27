using System.ComponentModel.DataAnnotations;

namespace EFiling.Api.Dtos;

/// <summary>
/// Dữ liệu gửi lên khi tạo hoặc sửa đơn đăng ký nhãn hiệu.
/// </summary>
public class ApplicationRequest
{
    /// <summary>Tên nhãn hiệu cần đăng ký.</summary>
    [Required(ErrorMessage = "Tên nhãn hiệu là bắt buộc.")]
    [StringLength(200, ErrorMessage = "Tên nhãn hiệu tối đa 200 ký tự.")]
    public string TrademarkName { get; set; } = string.Empty;

    /// <summary>Mô tả nhãn hiệu (màu sắc, ý nghĩa...).</summary>
    [StringLength(1000, ErrorMessage = "Mô tả tối đa 1000 ký tự.")]
    public string? Description { get; set; }

    /// <summary>Các nhóm Nice (từ 1 đến 45), cách nhau bằng dấu phẩy, ví dụ "9,35".</summary>
    [Required(ErrorMessage = "Nhóm sản phẩm/dịch vụ là bắt buộc.")]
    [StringLength(100, ErrorMessage = "Nhóm sản phẩm/dịch vụ tối đa 100 ký tự.")]
    [RegularExpression(@"^([1-9]|[1-3][0-9]|4[0-5])(,([1-9]|[1-3][0-9]|4[0-5]))*$",
        ErrorMessage = "Nhóm sản phẩm/dịch vụ phải là các số từ 1 đến 45, cách nhau bằng dấu phẩy, ví dụ 9,35.")]
    public string NiceClasses { get; set; } = string.Empty;

    /// <summary>Tên chủ đơn.</summary>
    [Required(ErrorMessage = "Tên chủ đơn là bắt buộc.")]
    [StringLength(200, ErrorMessage = "Tên chủ đơn tối đa 200 ký tự.")]
    public string ApplicantName { get; set; } = string.Empty;

    /// <summary>Địa chỉ chủ đơn.</summary>
    [Required(ErrorMessage = "Địa chỉ chủ đơn là bắt buộc.")]
    [StringLength(500, ErrorMessage = "Địa chỉ chủ đơn tối đa 500 ký tự.")]
    public string ApplicantAddress { get; set; } = string.Empty;
}