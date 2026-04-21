using System.ComponentModel.DataAnnotations;
using System.Text.Json;
using EFiling.Api.Data;
using EFiling.Api.Dtos;
using EFiling.Api.Entities;
using EFiling.Api.Exceptions;
using EFiling.Api.Security;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace EFiling.Api.Services;

/// <summary>
/// Xử lý thông báo thanh toán từ ngân hàng: kiểm chữ ký, ghi nhận khoản phí và chuyển đơn sang Paid.
/// </summary>
public class BankWebhookProcessor
{
    private readonly AppDbContext _db;
    private readonly ApplicationStatusChanger _statusChanger;
    private readonly AuditService _audit;
    private readonly BankOptions _bank;

    public BankWebhookProcessor(
        AppDbContext db,
        ApplicationStatusChanger statusChanger,
        AuditService audit,
        IOptions<BankOptions> bankOptions)
    {
        _db = db;
        _statusChanger = statusChanger;
        _audit = audit;
        _bank = bankOptions.Value;
    }

    /// <param name="body">Nội dung request đúng từng byte đã nhận; chữ ký được tính trên chính các byte này.</param>
    /// <param name="signature">Giá trị header chữ ký.</param>
    public async Task<BankWebhookResponse> ProcessAsync(byte[] body, string? signature)
    {
        if (!WebhookSignature.IsValid(body, signature, _bank.WebhookSecret))
        {
            throw new UnauthorizedException("Chữ ký webhook không hợp lệ.");
        }

        var request = Parse(body);

        var payment = await _db.Payments.AsNoTracking().FirstOrDefaultAsync(p => p.PaymentCode == request.PaymentCode)
                      ?? throw new NotFoundException($"Không có khoản phí với mã {request.PaymentCode}.");

        if (payment.Amount != request.Amount)
        {
            throw new BadRequestException("Số tiền không khớp với khoản phí.");
        }

        var usedByAnother = await _db.Payments.AnyAsync(
            p => p.BankTransactionId == request.TransactionId && p.Id != payment.Id);
        if (usedByAnother)
        {
            throw new BadRequestException("Mã giao dịch đã được dùng cho khoản phí khác.");
        }

        await using var transaction = await _db.Database.BeginTransactionAsync();

        // Chỉ một request đổi được Pending thành Paid: request đến sau chờ khóa dòng rồi thấy 0 dòng khớp.
        var paidAt = request.PaidAt!.Value.UtcDateTime;
        var updated = await _db.Payments
            .Where(p => p.Id == payment.Id && p.Status == PaymentStatus.Pending)
            .ExecuteUpdateAsync(set => set
                .SetProperty(p => p.Status, PaymentStatus.Paid)
                .SetProperty(p => p.BankTransactionId, request.TransactionId)
                .SetProperty(p => p.PaidAt, paidAt));

        if (updated == 0)
        {
            return new BankWebhookResponse { Result = BankWebhookResponse.AlreadyProcessed };
        }

        // Câu cập nhật ở trên chạy thẳng SQL nên đơn phải được nạp sau đó.
        var application = await _db.Applications.FirstAsync(a => a.Id == payment.ApplicationId);
        _statusChanger.Change(application, ApplicationStatus.Paid, actorId: null,
            note: $"Mã giao dịch {request.TransactionId}");
        _audit.Record(null, AuditActions.PaymentReceived, AuditEntityTypes.Payment, payment.Id, request.TransactionId);
        await _db.SaveChangesAsync();

        await transaction.CommitAsync();
        return new BankWebhookResponse { Result = BankWebhookResponse.Confirmed };
    }

    private static BankWebhookRequest Parse(byte[] body)
    {
        BankWebhookRequest? request;
        try
        {
            request = JsonSerializer.Deserialize<BankWebhookRequest>(body, JsonSerializerOptions.Web);
        }
        catch (JsonException)
        {
            throw new BadRequestException("Nội dung webhook không phải JSON hợp lệ.");
        }

        if (request is null)
        {
            throw new BadRequestException("Nội dung webhook trống.");
        }

        // Body được đọc thủ công nên [ApiController] không tự kiểm tra; gọi bộ kiểm tra bằng tay.
        var errors = new List<ValidationResult>();
        if (!Validator.TryValidateObject(request, new ValidationContext(request), errors, validateAllProperties: true))
        {
            throw new BadRequestException(string.Join(" ", errors.Select(e => e.ErrorMessage)));
        }

        return request;
    }
}
