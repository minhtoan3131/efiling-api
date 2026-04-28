using EFiling.Api.Dtos;
using EFiling.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace EFiling.Api.Controllers;

[ApiController]
[Route("api/public")]
public class PublicController : ControllerBase
{
    private readonly PublicLookupService _lookup;

    public PublicController(PublicLookupService lookup)
    {
        _lookup = lookup;
    }

    /// <summary>Tra cứu đơn theo số đơn, không cần đăng nhập. Đơn nháp (chưa có số) không tra cứu được.</summary>
    [HttpGet("applications/{applicationNumber}")]
    public async Task<ActionResult<PublicApplicationResponse>> GetApplication(string applicationNumber)
    {
        return await _lookup.GetApplicationAsync(applicationNumber);
    }
}