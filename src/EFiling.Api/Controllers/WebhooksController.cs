using EFiling.Api.Dtos;
using EFiling.Api.Security;
using EFiling.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace EFiling.Api.Controllers;

[ApiController]
[Route("api/webhooks")]
public class WebhooksController : ControllerBase
{
    private readonly BankWebhookProcessor _processor;

    public WebhooksController(BankWebhookProcessor processor)
    {
        _processor = processor;
    }

    /// <summary>
    /// Ngân hàng báo đã nhận tiền. Gửi JSON kèm header X-Signature: sha256=&lt;HMAC-SHA256 của nguyên văn body&gt;.
    /// Gọi lặp cùng một giao dịch vẫn trả 200 và không ghi nhận lần nữa.
    /// </summary>
    [HttpPost("bank")]
    public async Task<ActionResult<BankWebhookResponse>> Bank()
    {
        // Không dùng JWT: ngân hàng được xác thực bằng chữ ký. Body phải đọc thô, vì chữ ký tính trên từng byte.
        using var buffer = new MemoryStream();
        await Request.Body.CopyToAsync(buffer);

        var signature = Request.Headers[WebhookSignature.HeaderName].ToString();
        return await _processor.ProcessAsync(buffer.ToArray(), signature);
    }
}