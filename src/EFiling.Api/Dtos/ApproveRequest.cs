using System.ComponentModel.DataAnnotations;

namespace EFiling.Api.Dtos;

public class ApproveRequest
{
    [StringLength(500, ErrorMessage = "Ghi chú tối đa 500 ký tự.")]
    public string? Note { get; set; }
}