namespace EFiling.Api.Dtos;

/// <summary>
/// Kết quả đăng nhập thành công.
/// </summary>
public class TokenResponse
{
    /// <summary>JWT, gửi kèm mỗi request trong header <c>Authorization: Bearer ...</c>.</summary>
    public string AccessToken { get; set; } = string.Empty;

    public string TokenType { get; set; } = "Bearer";

    /// <summary>Thời điểm token hết hạn (UTC).</summary>
    public DateTime ExpiresAt { get; set; }
}