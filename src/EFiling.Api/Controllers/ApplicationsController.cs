using EFiling.Api.Dtos;
using EFiling.Api.Entities;
using EFiling.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EFiling.Api.Controllers;

[ApiController]
[Authorize(Roles = nameof(UserRole.Citizen))]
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
        return await _service.GetByIdAsync(id);
    }
    
    /// <summary>Nộp đơn: cấp số đơn và chuyển sang trạng thái chờ thanh toán. Chỉ đơn Draft nộp được.</summary>
    [HttpPost("{id:long}/submit")]
    public async Task<ActionResult<ApplicationResponse>> Submit(long id)
    {
        return await _service.SubmitAsync(id);
    }
    
    /// <summary>Khoản phí của đơn đã nộp: số tiền, mã đối chiếu, trạng thái và nội dung mã QR.</summary>
    [HttpGet("{id:long}/payment")]
    public async Task<ActionResult<PaymentResponse>> GetPayment(long id)
    {
        return await _service.GetPaymentAsync(id);
    }
    
    /// <summary>Lịch sử đổi trạng thái của một đơn, cũ nhất ở đầu.</summary>
    [HttpGet("{id:long}/history")]
    public async Task<ActionResult<List<StatusHistoryResponse>>> GetHistory(long id)
    {
        return await _service.GetHistoryAsync(id);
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
        await _service.UpdateAsync(id, request);
        return NoContent();
    }

    /// <summary>Xóa đơn. Chỉ đơn ở trạng thái Draft mới xóa được.</summary>
    [HttpDelete("{id:long}")]
    public async Task<IActionResult> Delete(long id)
    {
        await _service.DeleteAsync(id);
        return NoContent();
    }
}
