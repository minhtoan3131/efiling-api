using EFiling.Api.Data;
using EFiling.Api.Entities;

namespace EFiling.Api.Services;

/// <summary>
/// Ghi nhật ký thao tác. Chỉ thêm vào DbContext, không tự lưu: người gọi lưu cùng thay đổi nghiệp vụ.
/// </summary>
public class AuditService
{
    private readonly AppDbContext _db;

    public AuditService(AppDbContext db)
    {
        _db = db;
    }

    public void Record(long? userId, string action, string entityType, long? entityId = null, string? detail = null)
    {
        _db.AuditLogs.Add(new AuditLog
        {
            UserId = userId,
            Action = action,
            EntityType = entityType,
            EntityId = entityId,
            Detail = detail,
            CreatedAt = DateTime.UtcNow
        });
    }
}