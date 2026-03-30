using EFiling.Api.Data;
using EFiling.Api.Dtos;
using EFiling.Api.Entities;
using Microsoft.EntityFrameworkCore;

namespace EFiling.Api.Services;

/// <summary>
/// Nghiệp vụ quản lý đơn đăng ký nhãn hiệu.
/// </summary>
public class ApplicationService
{
    private readonly AppDbContext _db;
    private const int MaxPageSize = 50;

    public ApplicationService(AppDbContext db)
    {
        _db = db;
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
            Status = ApplicationStatus.Draft,
            CreatedAt = DateTime.UtcNow
        };

        _db.Applications.Add(entity);
        await _db.SaveChangesAsync();

        return ApplicationResponse.From(entity);
    }

    public async Task<ApplicationResponse?> GetByIdAsync(long id)
    {
        var entity = await _db.Applications.AsNoTracking().FirstOrDefaultAsync(a => a.Id == id);
        return entity is null ? null : ApplicationResponse.From(entity);
    }
    
    public async Task<PagedResult<ApplicationResponse>> ListAsync(ApplicationStatus? status, int page, int size)
    {
        // Giới hạn trang để (page - 1) * size không tràn int khi truyền page rất lớn.
        page = Math.Clamp(page, 1, int.MaxValue / MaxPageSize);
        size = Math.Clamp(size, 1, MaxPageSize);

        IQueryable<TrademarkApplication> query = _db.Applications.AsNoTracking();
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
    
    public async Task<ChangeResult> UpdateAsync(long id, ApplicationRequest request)
    {
        var entity = await _db.Applications.FindAsync(id);
        if (entity is null)
        {
            return ChangeResult.NotFound;
        }

        if (entity.Status != ApplicationStatus.Draft)
        {
            return ChangeResult.NotDraft;
        }

        entity.TrademarkName = request.TrademarkName;
        entity.Description = request.Description;
        entity.NiceClasses = request.NiceClasses;
        entity.ApplicantName = request.ApplicantName;
        entity.ApplicantAddress = request.ApplicantAddress;
        entity.UpdatedAt = DateTime.UtcNow;

        await _db.SaveChangesAsync();
        return ChangeResult.Success;
    }

    public async Task<ChangeResult> DeleteAsync(long id)
    {
        var entity = await _db.Applications.FindAsync(id);
        if (entity is null)
        {
            return ChangeResult.NotFound;
        }

        if (entity.Status != ApplicationStatus.Draft)
        {
            return ChangeResult.NotDraft;
        }

        _db.Applications.Remove(entity);
        await _db.SaveChangesAsync();
        return ChangeResult.Success;
    }

}