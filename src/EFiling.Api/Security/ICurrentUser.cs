namespace EFiling.Api.Security;

/// <summary>
/// Người dùng đang gọi API, lấy từ token của yêu cầu hiện tại.
/// </summary>
public interface ICurrentUser
{
    /// <summary>Id người dùng (claim "sub" trong token).</summary>
    long Id { get; }
}