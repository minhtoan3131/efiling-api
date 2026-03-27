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