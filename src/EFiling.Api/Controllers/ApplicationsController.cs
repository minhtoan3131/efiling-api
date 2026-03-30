using EFiling.Api.Dtos;
using EFiling.Api.Services;
using Microsoft.AspNetCore.Mvc;
using EFiling.Api.Entities;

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
    
    /// <summary>Danh sách đơn, có phân trang và lọc theo trạng thái. Mới nhất ở đầu.</summary>
    /// <param name="status">Chỉ lấy đơn ở trạng thái này; bỏ trống để lấy tất cả.</param>
    /// <param name="page">Số thứ tự trang, bắt đầu từ 1.</param>
    /// <param name="size">Số đơn mỗi trang, tối đa 50.</param>
    [HttpGet]
    public async Task<ActionResult<PagedResult<ApplicationResponse>>> List(
        ApplicationStatus? status, int page = 1, int size = 20)
    {
        return await _service.ListAsync(status, page, size);
    }
    
    /// <summary>Sửa đơn. Chỉ đơn ở trạng thái Draft mới sửa được.</summary>
    [HttpPut("{id:long}")]
    public async Task<IActionResult> Update(long id, ApplicationRequest request)
    {
        return ToActionResult(await _service.UpdateAsync(id, request));
    }

    /// <summary>Xóa đơn. Chỉ đơn ở trạng thái Draft mới xóa được.</summary>
    [HttpDelete("{id:long}")]
    public async Task<IActionResult> Delete(long id)
    {
        return ToActionResult(await _service.DeleteAsync(id));
    }

    private IActionResult ToActionResult(ChangeResult result)
    {
        return result switch
        {
            ChangeResult.Success => NoContent(),
            ChangeResult.NotFound => NotFound(),
            _ => Conflict(new ProblemDetails
            {
                Status = StatusCodes.Status409Conflict,
                Title = "Xung đột trạng thái",
                Detail = "Chỉ được sửa hoặc xóa đơn ở trạng thái Draft."
            })
        };
    }

}