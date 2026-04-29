using EFiling.Api.Dtos;
using EFiling.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace EFiling.Api.Controllers;

[ApiController]
[Route("api/public")]
public class PublicController : ControllerBase
{
    private readonly PublicLookupService _lookup;
    private readonly DecisionService _decisions;

    public PublicController(PublicLookupService lookup, DecisionService decisions)
    {
        _lookup = lookup;
        _decisions = decisions;
    }

    /// <summary>Tra cứu đơn theo số đơn, không cần đăng nhập. Đơn nháp (chưa có số) không tra cứu được.</summary>
    [HttpGet("applications/{applicationNumber}")]
    public async Task<ActionResult<PublicApplicationResponse>> GetApplication(string applicationNumber)
    {
        return await _lookup.GetApplicationAsync(applicationNumber);
    }

    /// <summary>Tải file PDF quyết định của đơn đã được cấp.</summary>
    [HttpGet("decisions/{applicationNumber}/pdf")]
    public async Task<IActionResult> GetDecisionPdf(string applicationNumber)
    {
        var (content, fileName) = await _decisions.GetPdfAsync(applicationNumber);
        return File(content, "application/pdf", fileName);
    }

    /// <summary>Kiểm tra file PDF quyết định chưa bị sửa và chữ ký còn đúng.</summary>
    [HttpGet("decisions/{applicationNumber}/verify")]
    public async Task<ActionResult<DecisionVerificationResponse>> VerifyDecision(string applicationNumber)
    {
        return await _decisions.VerifyAsync(applicationNumber);
    }
}