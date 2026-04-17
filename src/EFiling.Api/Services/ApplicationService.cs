using EFiling.Api.Data;
using EFiling.Api.Dtos;
using EFiling.Api.Entities;
using EFiling.Api.Exceptions;
using EFiling.Api.Payments;
using EFiling.Api.Security;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace EFiling.Api.Services;

/// <summary>
/// Nghiệp vụ quản lý đơn đăng ký nhãn hiệu.
/// </summary>
public class ApplicationService
{
    private readonly AppDbContext _db;
    private readonly ICurrentUser _currentUser;
    private readonly ApplicationStatusChanger _statusChanger;
    private readonly ApplicationNumberGenerator _numberGenerator;
    private readonly AuditService _audit;
    private readonly PaymentOptions _payment;

    public ApplicationService(
        AppDbContext db,
        ICurrentUser currentUser,
        ApplicationStatusChanger statusChanger,
        ApplicationNumberGenerator numberGenerator,
        AuditService audit,
        IOptions<PaymentOptions> paymentOptions)
    {
        _db = db;
        _currentUser = currentUser;
        _statusChanger = statusChanger;
        _numberGenerator = numberGenerator;
        _audit = audit;
        _payment = paymentOptions.Value;
    }

    public async Task<ApplicationResponse> CreateAsync(ApplicationRequest request)
    {
        var entity = new TrademarkApplication
        {
            TrademarkName = request.TrademarkName,
            Description = request.Description,
            NiceClasses = request.NiceClasses,
            ApplicantName = request.ApplicantName,
            ApplicantAddress = request.ApplicantAddress,
            OwnerId = _currentUser.Id,
            Status = ApplicationStatus.Draft,
            CreatedAt = DateTime.UtcNow
        };

        await using var transaction = await _db.Database.BeginTransactionAsync();

        _db.Applications.Add(entity);
        _statusChanger.RecordCreation(entity, entity.OwnerId);
        await _db.SaveChangesAsync();

        // Cần entity.Id nên ghi nhật ký sau khi lưu đơn, cùng transaction.
        _audit.Record(entity.OwnerId, AuditActions.ApplicationCreated, AuditEntityTypes.Application, entity.Id);
        await _db.SaveChangesAsync();
        await transaction.CommitAsync();

        return ApplicationResponse.From(entity);
    }

    public async Task<ApplicationResponse> GetByIdAsync(long id)
    {
        var ownerId = _currentUser.Id;
        var entity = await _db.Applications.AsNoTracking()
                         .FirstOrDefaultAsync(a => a.Id == id && a.OwnerId == ownerId)
                     ?? throw NotFound(id);

        return ApplicationResponse.From(entity);
    }

    /// <summary>Nộp đơn: đổi trạng thái, ghi lịch sử, cấp số đơn và tạo khoản phí trong cùng một transaction.</summary>
    public async Task<ApplicationResponse> SubmitAsync(long id)
    {
        var ownerId = _currentUser.Id;
        var now = DateTime.UtcNow;

        // Phải làm trước khi mở transaction.
        await _numberGenerator.EnsureCounterAsync(now.Year);

        await using var transaction = await _db.Database.BeginTransactionAsync();

        var entity = await _db.Applications.FirstOrDefaultAsync(a => a.Id == id && a.OwnerId == ownerId)
                     ?? throw NotFound(id);

        // Kiểm tra quy tắc trước khi lấy số để lần nộp bị từ chối không tiêu hao số.
        _statusChanger.Change(entity, ApplicationStatus.PendingPayment, ownerId);

        entity.ApplicationNumber = await _numberGenerator.NextAsync(now.Year);
        entity.SubmittedAt = now;

        _db.Payments.Add(new Payment
        {
            ApplicationId = entity.Id,
            Amount = _payment.Fee,
            PaymentCode = entity.ApplicationNumber,
            QrContent = VietQrBuilder.Build(
                _payment.BankBin, _payment.AccountNumber, _payment.Fee, entity.ApplicationNumber),
            Status = PaymentStatus.Pending,
            CreatedAt = now
        });

        _audit.Record(ownerId, AuditActions.ApplicationSubmitted, AuditEntityTypes.Application, entity.Id,
            entity.ApplicationNumber);
        await _db.SaveChangesAsync();

        await transaction.CommitAsync();
        return ApplicationResponse.From(entity);
    }

    /// <summary>Khoản phí của một đơn; đơn của người khác hoặc đơn chưa nộp đều trả về không tìm thấy.</summary>
    public async Task<PaymentResponse> GetPaymentAsync(long id)
    {
        var ownerId = _currentUser.Id;
        var payment = await _db.Payments.AsNoTracking()
                          .FirstOrDefaultAsync(p => p.ApplicationId == id && p.Application.OwnerId == ownerId)
                      ?? throw new NotFoundException($"Không tìm thấy khoản phí của đơn có id {id}.");

        return PaymentResponse.From(payment);
    }

    public async Task<List<StatusHistoryResponse>> GetHistoryAsync(long id)
    {
        var ownerId = _currentUser.Id;
        var exists = await _db.Applications.AnyAsync(a => a.Id == id && a.OwnerId == ownerId);
        if (!exists)
        {
            throw NotFound(id);
        }

        var items = await _db.StatusHistories.AsNoTracking()
            .Where(h => h.ApplicationId == id)
            .OrderBy(h => h.CreatedAt)
            .ThenBy(h => h.Id)
            .ToListAsync();

        return items.Select(StatusHistoryResponse.From).ToList();
    }

    public async Task<PagedResult<ApplicationResponse>> ListAsync(ApplicationStatus? status, int page, int size)
    {
        (page, size) = Paging.Normalize(page, size);

        var ownerId = _currentUser.Id;
        IQueryable<TrademarkApplication> query = _db.Applications.AsNoTracking()
            .Where(a => a.OwnerId == ownerId);
        if (status is not null)
        {
            query = query.Where(a => a.Status == status.Value);
        }

        var totalCount = await query.CountAsync();
        var entities = await query
            .OrderByDescending(a => a.CreatedAt)
            .ThenByDescending(a => a.Id)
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

    public async Task UpdateAsync(long id, ApplicationRequest request)
    {
        var entity = await FindDraftAsync(id);

        entity.TrademarkName = request.TrademarkName;
        entity.Description = request.Description;
        entity.NiceClasses = request.NiceClasses;
        entity.ApplicantName = request.ApplicantName;
        entity.ApplicantAddress = request.ApplicantAddress;
        entity.UpdatedAt = DateTime.UtcNow;
        entity.Version++;

        _audit.Record(_currentUser.Id, AuditActions.ApplicationUpdated, AuditEntityTypes.Application, entity.Id);
        await _db.SaveChangesAsync();
    }

    public async Task DeleteAsync(long id)
    {
        var entity = await FindDraftAsync(id);

        _db.Applications.Remove(entity);
        _audit.Record(_currentUser.Id, AuditActions.ApplicationDeleted, AuditEntityTypes.Application, entity.Id);
        await _db.SaveChangesAsync();
    }

    /// <summary>Lấy đơn của người dùng hiện tại để sửa hoặc xóa; chỉ đơn ở trạng thái Draft mới được phép.</summary>
    private async Task<TrademarkApplication> FindDraftAsync(long id)
    {
        var ownerId = _currentUser.Id;
        var entity = await _db.Applications.FirstOrDefaultAsync(a => a.Id == id && a.OwnerId == ownerId)
                     ?? throw NotFound(id);

        if (entity.Status != ApplicationStatus.Draft)
        {
            throw new ConflictException(
                $"Chỉ được sửa hoặc xóa đơn ở trạng thái Draft; đơn {id} đang ở trạng thái {entity.Status}.");
        }

        return entity;
    }

    private static NotFoundException NotFound(long id) => new($"Không tìm thấy đơn có id {id}.");
}
