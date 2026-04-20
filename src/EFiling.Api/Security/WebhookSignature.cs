using System.Security.Cryptography;
using System.Text;

namespace EFiling.Api.Security;

/// <summary>
/// Tạo và kiểm tra chữ ký HMAC-SHA256 của webhook ngân hàng.
/// </summary>
public static class WebhookSignature
{
    public const string HeaderName = "X-Signature";

    private const string Prefix = "sha256=";

    /// <summary>Tính chữ ký của nội dung request, dạng "sha256=" kèm chuỗi hex in thường.</summary>
    public static string Compute(byte[] body, string secret)
    {
        var hash = HMACSHA256.HashData(Encoding.UTF8.GetBytes(secret), body);
        return Prefix + Convert.ToHexStringLower(hash);
    }

    public static bool IsValid(byte[] body, string? signature, string secret)
    {
        if (string.IsNullOrWhiteSpace(signature))
        {
            return false;
        }

        var expected = Encoding.ASCII.GetBytes(Compute(body, secret));
        var actual = Encoding.ASCII.GetBytes(signature.Trim().ToLowerInvariant());

        // So sánh trong thời gian không phụ thuộc vào chỗ hai chuỗi bắt đầu khác nhau.
        return CryptographicOperations.FixedTimeEquals(expected, actual);
    }
}