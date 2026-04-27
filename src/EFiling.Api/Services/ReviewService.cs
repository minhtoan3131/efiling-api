using EFiling.Api.Data;
using EFiling.Api.Dtos;
using EFiling.Api.Entities;
using EFiling.Api.Exceptions;
using EFiling.Api.Security;
using Microsoft.EntityFrameworkCore;

namespace EFiling.Api.Services;

public class ReviewService
{
    private readonly AppDbContext _db;
    private readonly ICurrentUser _currentUser;
    private readonly ApplicationStatusChanger _statusChanger;
    private readonly AuditService _audit;
    private readonly DecisionService _decisions;

    public ReviewService(
        AppDbContext db,
        ICurrentUser currentUser,
        ApplicationStatusChanger statusChanger,
        AuditService audit,
        DecisionService decisions)
    {
        _db = db;
        _currentUser = currentUser;
        _statusChanger = statusChanger;
        _audit = audit;
        _decisions = decisions;
    }

    public async Task<PagedResult<ApplicationResponse>> ListAsync(ApplicationStatus? status, int page, int size)
    {
        (page, size) = Paging.Normalize(page, size);

        IQueryable<TrademarkApplication> query = _db.Applications.AsNoTracking()
            .Where(a => a.Status != ApplicationStatus.Draft);
        if (status is not null)
        {
            query = query.Where(a => a.Status == status.Value);
        }

        var totalCount = await query.CountAsync();
        var entities = await query
            .OrderBy(a => a.SubmittedAt)
            .ThenBy(a => a.Id)
            .Skip((page - 1) * size)
            .Take(size)
            .ToListAsync();

        return new PagedResult<ApplicationResponse>
        {
            Items = entities.Select(ApplicationResponse.From).ToList(),
            Page = page,
            Size = size,
            TotalCount = totalCount
        };
    }

    public async Task<ApplicationResponse> StartAsync(long id)
    {
        var entity = await FindSubmittedAsync(id);

        _statusChanger.Change(entity, ApplicationStatus.UnderReview, _currentUser.Id);
        _audit.Record(_currentUser.Id, AuditActions.ReviewStarted, AuditEntityTypes.Application, entity.Id);
        await _db.SaveChangesAsync();

        return ApplicationResponse.From(entity);
    }

    public async Task<ApplicationResponse> ApproveAsync(long id, string? note)
    {
        var entity = await FindSubmittedAsync(id);
        var officerName = await _db.Users
            .Where(u => u.Id == _currentUser.Id)
            .Select(u => u.FullName)
            .FirstAsync();

        // Đổi trạng thái, lịch sử, nhật ký và quyết định cùng nằm trong một lần SaveChanges (một transaction).
        // Ký lỗi thì ném exception trước khi lưu: đơn vẫn ở UnderReview, không có gì được ghi.
        _statusChanger.Change(entity, ApplicationStatus.Approved, _currentUser.Id, note);
        _decisions.Issue(entity, officerName);
        _audit.Record(_currentUser.Id, AuditActions.ApplicationApproved, AuditEntityTypes.Application, entity.Id);
        await _db.SaveChangesAsync();

        return ApplicationResponse.From(entity);
    }

    public Task<ApplicationResponse> RejectAsync(long id, string reason) =>
        DecideAsync(id, ApplicationStatus.Rejected, AuditActions.ApplicationRejected, reason);

    private async Task<ApplicationResponse> DecideAsync(
        long id, ApplicationStatus decision, string auditAction, string? note)
    {
        var entity = await FindSubmittedAsync(id);

        _statusChanger.Change(entity, decision, _currentUser.Id, note);
        _audit.Record(_currentUser.Id, auditAction, AuditEntityTypes.Application, entity.Id);
        await _db.SaveChangesAsync();

        return ApplicationResponse.From(entity);
    }

    /// <summary>Chuyên viên không thấy đơn nháp: đơn nháp được xem như không tồn tại.</summary>
    private async Task<TrademarkApplication> FindSubmittedAsync(long id)
    {
        return await _db.Applications.FirstOrDefaultAsync(a => a.Id == id && a.Status != ApplicationStatus.Draft)
               ?? throw new NotFoundException($"Không tìm thấy đơn có id {id}.");
    }
}
