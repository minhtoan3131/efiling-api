using System.ComponentModel.DataAnnotations;

namespace EFiling.Api.Dtos;

public class RejectRequest
{
    [Required(ErrorMessage = "Lý do từ chối là bắt buộc.")]
    [StringLength(500, ErrorMessage = "Lý do từ chối tối đa 500 ký tự.")]
    public string Reason { get; set; } = string.Empty;
}