namespace EFiling.Api.Entities;

/// <summary>
/// Quyết định cấp văn bằng bảo hộ: file PDF và chữ ký số của nó.
/// </summary>
public class Decision
{
    public long Id { get; set; }

    public long ApplicationId { get; set; }

    public TrademarkApplication Application { get; set; } = null!;

    /// <summary>Số quyết định, dạng <c>QD-4-2026-00001</c>.</summary>
    public string DecisionNumber { get; set; } = string.Empty;

    /// <summary>Nội dung file PDF đã ký, đúng từng byte đã đem đi ký.</summary>
    public byte[] PdfContent { get; set; } = [];

    /// <summary>SHA-256 của <see cref="PdfContent"/>, viết hex thường.</summary>
    public string FileHash { get; set; } = string.Empty;

    /// <summary>Chữ ký RSA trên <see cref="PdfContent"/>, mã hóa base64.</summary>
    public string Signature { get; set; } = string.Empty;

    /// <summary>Dấu vân tay (SHA-1, hex hoa) của chứng thư dùng để ký.</summary>
    public string CertificateThumbprint { get; set; } = string.Empty;

    /// <summary>Chứng thư công khai (DER, base64) để xác minh về sau, kể cả khi đã đổi khóa.</summary>
    public string Certificate { get; set; } = string.Empty;

    public DateTime SignedAt { get; set; }

    public DateTime CreatedAt { get; set; }
}