using EFiling.Api.Dtos;
using EFiling.Api.Entities;
using EFiling.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EFiling.Api.Controllers;

[ApiController]
[Authorize(Roles = nameof(UserRole.Officer))]
[Route("api/review/applications")]
public class ReviewController : ControllerBase
{
    private readonly ReviewService _service;

    public ReviewController(ReviewService service)
    {
        _service = service;
    }

    /// <summary>Hàng đợi thẩm định: các đơn đã nộp, cũ nhất ở đầu.</summary>
    /// <param name="status">Chỉ lấy đơn ở trạng thái này; bỏ trống để lấy tất cả.</param>
    /// <param name="page">Số thứ tự trang, bắt đầu từ 1.</param>
    /// <param name="size">Số đơn mỗi trang, tối đa 50.</param>
    [HttpGet]
    public async Task<ActionResult<PagedResult<ApplicationResponse>>> List(
        ApplicationStatus? status, int page = 1, int size = 20)
    {
        return await _service.ListAsync(status, page, size);
    }

    /// <summary>Bắt đầu thẩm định. Chỉ đơn đã thanh toán (Paid) mới bắt đầu được.</summary>
    [HttpPost("{id:long}/start")]
    public async Task<ActionResult<ApplicationResponse>> Start(long id)
    {
        return await _service.StartAsync(id);
    }

    /// <summary>Cấp văn bằng. Chỉ đơn đang thẩm định (UnderReview) mới cấp được.</summary>
    [HttpPost("{id:long}/approve")]
    public async Task<ActionResult<ApplicationResponse>> Approve(long id, ApproveRequest? request)
    {
        return await _service.ApproveAsync(id, request?.Note);
    }

    /// <summary>Từ chối đơn, bắt buộc có lý do. Chỉ đơn đang thẩm định (UnderReview) mới từ chối được.</summary>
    [HttpPost("{id:long}/reject")]
    public async Task<ActionResult<ApplicationResponse>> Reject(long id, RejectRequest request)
    {
        return await _service.RejectAsync(id, request.Reason);
    }
}