using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;

namespace EFiling.Api.Signing;

/// <summary>
/// Chữ ký RSA: băm SHA-256 rồi ký, đệm PKCS#1 v1.5. Chữ ký nằm riêng, không nhúng vào dữ liệu.
/// </summary>
public class DigitalSigner : IDigitalSigner
{
    public byte[] Sign(byte[] data, X509Certificate2 certificate)
    {
        using var rsa = certificate.GetRSAPrivateKey()
                        ?? throw new InvalidOperationException("Chứng thư không có khóa riêng để ký.");
        return rsa.SignData(data, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
    }

    public bool Verify(byte[] data, byte[] signature, X509Certificate2 certificate)
    {
        using var rsa = certificate.GetRSAPublicKey()
                        ?? throw new InvalidOperationException("Chứng thư không có khóa công khai RSA.");
        return rsa.VerifyData(data, signature, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
    }
}