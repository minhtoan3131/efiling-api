using EFiling.Api.Entities;

namespace EFiling.Api.Dtos;

/// <summary>
/// Thông tin đơn đăng ký nhãn hiệu trả về cho client.
/// </summary>
public class ApplicationResponse
{
    public long Id { get; set; }

    public string TrademarkName { get; set; } = string.Empty;

    public string? Description { get; set; }

    public string NiceClasses { get; set; } = string.Empty;

    public string ApplicantName { get; set; } = string.Empty;

    public string ApplicantAddress { get; set; } = string.Empty;

    /// <summary>Số đơn; null khi chưa nộp.</summary>
    public string? ApplicationNumber { get; set; }

    public ApplicationStatus Status { get; set; }

    public DateTime CreatedAt { get; set; }

    /// <summary>Thời điểm nộp; null khi chưa nộp.</summary>
    public DateTime? SubmittedAt { get; set; }

    public DateTime? UpdatedAt { get; set; }

    /// <summary>Chuyển entity thành dữ liệu trả về.</summary>
    public static ApplicationResponse From(TrademarkApplication entity) => new()
    {
        Id = entity.Id,
        TrademarkName = entity.TrademarkName,
        Description = entity.Description,
        NiceClasses = entity.NiceClasses,
        ApplicantName = entity.ApplicantName,
        ApplicantAddress = entity.ApplicantAddress,
        ApplicationNumber = entity.ApplicationNumber,
        Status = entity.Status,
        CreatedAt = entity.CreatedAt,
        SubmittedAt = entity.SubmittedAt,
        UpdatedAt = entity.UpdatedAt
    };
}