using System.Text.Json;
using EFiling.Api.Data;
using EFiling.Api.Dtos;
using EFiling.Api.Exceptions;
using EFiling.Api.Security;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace EFiling.Api.Services;

/// <summary>
/// Giả lập ngân hàng: dựng thông báo thanh toán, ký bằng khóa bí mật dùng chung rồi đưa vào đúng đường xử lý của webhook.
/// </summary>
public class BankSimulatorService
{
    private readonly AppDbContext _db;
    private readonly BankWebhookProcessor _processor;
    private readonly BankOptions _bank;

    public BankSimulatorService(AppDbContext db, BankWebhookProcessor processor, IOptions<BankOptions> bankOptions)
    {
        _db = db;
        _processor = processor;
        _bank = bankOptions.Value;
    }

    public async Task<BankWebhookResponse> PayAsync(long applicationId, SimulatedPaymentRequest? request)
    {
        var payment = await _db.Payments.AsNoTracking().FirstOrDefaultAsync(p => p.ApplicationId == applicationId)
                      ?? throw new NotFoundException($"Đơn {applicationId} chưa có khoản phí.");

        var body = JsonSerializer.SerializeToUtf8Bytes(new
        {
            transactionId = request?.TransactionId ?? $"SIM-{applicationId}",
            paymentCode = payment.PaymentCode,
            amount = request?.Amount ?? payment.Amount,
            paidAt = DateTimeOffset.UtcNow
        }, JsonSerializerOptions.Web);

        var signature = WebhookSignature.Compute(body, _bank.WebhookSecret);
        return await _processor.ProcessAsync(body, signature);
    }
}