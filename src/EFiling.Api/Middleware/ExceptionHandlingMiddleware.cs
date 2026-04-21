using EFiling.Api.Exceptions;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EFiling.Api.Middleware;

/// <summary>
/// Bắt mọi exception chưa được xử lý và trả về lỗi theo chuẩn ProblemDetails.
/// </summary>
public class ExceptionHandlingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<ExceptionHandlingMiddleware> _logger;

    public ExceptionHandlingMiddleware(RequestDelegate next, ILogger<ExceptionHandlingMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (BadRequestException ex)
        {
            await WriteProblemAsync(context, StatusCodes.Status400BadRequest, "Dữ liệu không hợp lệ", ex.Message);
        }
        catch (UnauthorizedException ex)
        {
            await WriteProblemAsync(context, StatusCodes.Status401Unauthorized, "Chưa xác thực", ex.Message);
        }
        catch (NotFoundException ex)
        {
            await WriteProblemAsync(context, StatusCodes.Status404NotFound, "Không tìm thấy", ex.Message);
        }
        catch (ConflictException ex)
        {
            await WriteProblemAsync(context, StatusCodes.Status409Conflict, "Xung đột dữ liệu", ex.Message);
        }
        catch (DbUpdateConcurrencyException)
        {
            // Thao tác đến sau bị từ chối để không ghi đè thao tác trước.
            await WriteProblemAsync(context, StatusCodes.Status409Conflict, "Xung đột dữ liệu",
                "Đơn vừa được thay đổi bởi một thao tác khác. Vui lòng tải lại và thử lại.");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Lỗi không xử lý được khi gọi {Method} {Path}",
                context.Request.Method, context.Request.Path);

            // Không trả chi tiết lỗi ra ngoài để tránh lộ thông tin nội bộ.
            await WriteProblemAsync(context, StatusCodes.Status500InternalServerError,
                "Lỗi hệ thống", "Đã xảy ra lỗi ngoài dự kiến. Vui lòng thử lại sau.");
        }
    }

    private static Task WriteProblemAsync(HttpContext context, int status, string title, string detail)
    {
        var problem = new ProblemDetails
        {
            Status = status,
            Title = title,
            Detail = detail,
            Instance = context.Request.Path
        };

        context.Response.StatusCode = status;
        return context.Response.WriteAsJsonAsync(problem, options: null, contentType: "application/problem+json");
    }
}
