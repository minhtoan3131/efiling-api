namespace EFiling.Api.Exceptions;

/// <summary>
/// Xác thực thất bại (ví dụ sai email hoặc mật khẩu). Middleware chuyển thành HTTP 401.
/// </summary>
public class UnauthorizedException : Exception
{
    public UnauthorizedException(string message) : base(message)
    {
    }
}