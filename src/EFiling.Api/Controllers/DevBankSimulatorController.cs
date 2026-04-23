using EFiling.Api.Dtos;
using EFiling.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EFiling.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/dev/bank-simulator")]
public class DevBankSimulatorController : ControllerBase
{
    private readonly BankSimulatorService _service;
    private readonly IWebHostEnvironment _environment;

    public DevBankSimulatorController(BankSimulatorService service, IWebHostEnvironment environment)
    {
        _service = service;
        _environment = environment;
    }

    /// <summary>
    /// Giả lập ngân hàng báo đã nhận tiền cho một đơn. Chỉ dùng khi phát triển; môi trường khác trả 404.
    /// Gọi hai lần với cùng mã giao dịch để thấy kết quả AlreadyProcessed.
    /// </summary>
    [HttpPost("{applicationId:long}/pay")]
    public async Task<ActionResult<BankWebhookResponse>> Pay(long applicationId, SimulatedPaymentRequest? request)
    {
        if (!_environment.IsDevelopment())
        {
            return NotFound();
        }

        return await _service.PayAsync(applicationId, request);
    }
}