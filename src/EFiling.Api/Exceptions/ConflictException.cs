namespace EFiling.Api.Exceptions;

/// <summary>
/// Thao tác không hợp lệ với trạng thái hiện tại của dữ liệu. Middleware chuyển thành HTTP 409.
/// </summary>
public class ConflictException : Exception
{
    public ConflictException(string message) : base(message)
    {
    }
}