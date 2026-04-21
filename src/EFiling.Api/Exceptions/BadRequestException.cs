namespace EFiling.Api.Exceptions;

/// <summary>
/// Dữ liệu gửi lên không hợp lệ ở chỗ mà validation của model không bắt được. Middleware chuyển thành HTTP 400.
/// </summary>
public class BadRequestException : Exception
{
    public BadRequestException(string message) : base(message)
    {
    }
}