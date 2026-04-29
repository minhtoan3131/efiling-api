namespace EFiling.Api.Dtos;

public class DecisionVerificationResponse
{
    public bool Valid { get; set; }

    /// <summary>SHA-256 (hex) tính lại từ file PDF đang lưu.</summary>
    public string FileHash { get; set; } = string.Empty;

    public DateTime SignedAt { get; set; }

    public string CertificateThumbprint { get; set; } = string.Empty;

    public string CertificateSubject { get; set; } = string.Empty;

    public string Message { get; set; } = string.Empty;
}