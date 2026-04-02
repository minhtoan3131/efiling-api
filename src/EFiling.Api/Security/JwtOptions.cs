namespace EFiling.Api.Security;

/// <summary>
/// Cấu hình JWT, đọc từ mục "Jwt" trong cấu hình ứng dụng.
/// </summary>
public class JwtOptions
{
    public const string SectionName = "Jwt";

    /// <summary>Đơn vị phát hành token.</summary>
    public string Issuer { get; set; } = string.Empty;

    /// <summary>Đối tượng được phép dùng token.</summary>
    public string Audience { get; set; } = string.Empty;

    /// <summary>Khóa bí mật dùng để ký token (HS256), tối thiểu 32 ký tự.</summary>
    public string Key { get; set; } = string.Empty;

    /// <summary>Thời gian sống của token, tính bằng phút.</summary>
    public int ExpiresInMinutes { get; set; } = 60;
}