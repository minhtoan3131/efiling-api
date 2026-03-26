using EFiling.Api.Dtos;
using EFiling.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace EFiling.Api.Controllers;

[ApiController]
[Route("api/applications")]
public class ApplicationsController : ControllerBase
{
    private readonly ApplicationService _service;

    public ApplicationsController(ApplicationService service)
    {
        _service = service;
    }

    /// <summary>Tạo đơn mới ở trạng thái Draft.</summary>
    [HttpPost]
    public async Task<ActionResult<ApplicationResponse>> Create(ApplicationRequest request)
    {
        var response = await _service.CreateAsync(request);
        return CreatedAtAction(nameof(GetById), new { id = response.Id }, response);
    }

    /// <summary>Xem một đơn theo id.</summary>
    [HttpGet("{id:long}")]
    public async Task<ActionResult<ApplicationResponse>> GetById(long id)
    {
        var response = await _service.GetByIdAsync(id);
        if (response is null)
        {
            return NotFound();
        }

        return response;
    }
}