namespace EFiling.Api.Entities;

/// <summary>
/// Một lần đổi trạng thái của đơn.
/// </summary>
public class StatusHistory
{
    public long Id { get; set; }

    public long ApplicationId { get; set; }

    public TrademarkApplication Application { get; set; } = null!;

    /// <summary>Trạng thái trước đó; null ở dòng đầu tiên (lúc tạo đơn).</summary>
    public ApplicationStatus? FromStatus { get; set; }

    public ApplicationStatus ToStatus { get; set; }

    /// <summary>Id người thực hiện; null nếu do hệ thống.</summary>
    public long? ActorId { get; set; }

    public string? Note { get; set; }

    public DateTime CreatedAt { get; set; }
}