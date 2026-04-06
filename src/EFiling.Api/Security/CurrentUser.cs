namespace EFiling.Api.Security;

/// <summary>
/// Đọc người dùng hiện tại từ <see cref="HttpContext"/> của yêu cầu đang xử lý.
/// </summary>
public class CurrentUser : ICurrentUser
{
    private readonly IHttpContextAccessor _httpContextAccessor;

    public CurrentUser(IHttpContextAccessor httpContextAccessor)
    {
        _httpContextAccessor = httpContextAccessor;
    }

    public long Id
    {
        get
        {
            var value = _httpContextAccessor.HttpContext?.User.FindFirst(JwtClaimNames.Subject)?.Value;
            return long.TryParse(value, out var id)
                ? id
                : throw new InvalidOperationException("Yêu cầu hiện tại không có người dùng đã đăng nhập.");
        }
    }
}