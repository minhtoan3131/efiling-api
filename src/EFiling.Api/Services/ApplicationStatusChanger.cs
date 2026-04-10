using EFiling.Api.Data;
using EFiling.Api.Entities;
using EFiling.Api.Workflow;

namespace EFiling.Api.Services;

/// <summary>
/// Nơi duy nhất đổi trạng thái của đơn. Chỉ thêm thay đổi vào DbContext; người gọi tự lưu.
/// </summary>
public class ApplicationStatusChanger
{
    private readonly AppDbContext _db;

    public ApplicationStatusChanger(AppDbContext db)
    {
        _db = db;
    }

    /// <summary>Ghi dòng lịch sử đầu tiên (null → Draft) cho đơn vừa thêm vào DbContext.</summary>
    public void RecordCreation(TrademarkApplication application, long actorId)
    {
        _db.StatusHistories.Add(new StatusHistory
        {
            Application = application,
            FromStatus = null,
            ToStatus = application.Status,
            ActorId = actorId,
            CreatedAt = application.CreatedAt
        });
    }

    public void Change(TrademarkApplication application, ApplicationStatus to, long? actorId, string? note = null)
    {
        var from = application.Status;
        ApplicationWorkflow.EnsureCanTransition(from, to);

        var now = DateTime.UtcNow;
        application.Status = to;
        application.UpdatedAt = now;
        application.Version++;

        _db.StatusHistories.Add(new StatusHistory
        {
            ApplicationId = application.Id,
            FromStatus = from,
            ToStatus = to,
            ActorId = actorId,
            Note = note,
            CreatedAt = now
        });
    }
}