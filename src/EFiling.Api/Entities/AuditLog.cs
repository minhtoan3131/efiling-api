namespace EFiling.Api.Entities;

/// <summary>
/// Nhật ký một thao tác: ai làm gì, với đối tượng nào, lúc nào.
/// </summary>
public class AuditLog
{
    public long Id { get; set; }

    /// <summary>Id người thực hiện; null khi chưa xác định được (ví dụ đăng nhập thất bại).</summary>
    public long? UserId { get; set; }

    public string Action { get; set; } = string.Empty;

    public string EntityType { get; set; } = string.Empty;

    public long? EntityId { get; set; }

    /// <summary>Thông tin thêm; không được chứa mật khẩu hay token.</summary>
    public string? Detail { get; set; }

    public DateTime CreatedAt { get; set; }
}