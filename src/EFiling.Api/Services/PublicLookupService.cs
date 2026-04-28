using EFiling.Api.Data;
using EFiling.Api.Dtos;
using EFiling.Api.Exceptions;
using Microsoft.EntityFrameworkCore;

namespace EFiling.Api.Services;

public class PublicLookupService
{
    private readonly AppDbContext _db;

    public PublicLookupService(AppDbContext db)
    {
        _db = db;
    }

    public async Task<PublicApplicationResponse> GetApplicationAsync(string applicationNumber)
    {
        // Chỉ chọn đúng các cột công bố: không nạp cả entity, và không kéo cột PDF của quyết định.
        var result = await (
                from a in _db.Applications.AsNoTracking()
                where a.ApplicationNumber == applicationNumber
                join d in _db.Decisions on a.Id equals d.ApplicationId into decisions
                from d in decisions.DefaultIfEmpty()
                select new PublicApplicationResponse
                {
                    ApplicationNumber = a.ApplicationNumber!,
                    TrademarkName = a.TrademarkName,
                    NiceClasses = a.NiceClasses,
                    Status = a.Status,
                    SubmittedAt = a.SubmittedAt,
                    DecisionNumber = d.DecisionNumber,
                    DecisionSignedAt = d != null ? d.SignedAt : null
                })
            .FirstOrDefaultAsync();

        return result ?? throw new NotFoundException($"Không tìm thấy đơn có số {applicationNumber}.");
    }
}