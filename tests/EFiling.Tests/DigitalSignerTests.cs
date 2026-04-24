using System.Security.Cryptography.X509Certificates;
using System.Text;
using EFiling.Api.Signing;

namespace EFiling.Tests;

public class DigitalSignerTests
{
    private static readonly X509Certificate2 Certificate = SigningCertificateProvider.CreateSelfSigned();
    private static readonly byte[] Data = Encoding.UTF8.GetBytes("Quyết định cấp văn bằng QD-4-2026-00001");

    private readonly DigitalSigner _signer = new();

    [Fact]
    public void Verify_AfterSign_ReturnsTrue()
    {
        var signature = _signer.Sign(Data, Certificate);

        Assert.True(_signer.Verify(Data, signature, Certificate));
    }

    [Fact]
    public void Verify_WhenDataChangedByOneByte_ReturnsFalse()
    {
        var signature = _signer.Sign(Data, Certificate);
        var tampered = (byte[])Data.Clone();
        tampered[0] ^= 0x01;

        Assert.False(_signer.Verify(tampered, signature, Certificate));
    }

    [Fact]
    public void Verify_WhenSignatureChangedByOneByte_ReturnsFalse()
    {
        var signature = _signer.Sign(Data, Certificate);
        signature[10] ^= 0x01;

        Assert.False(_signer.Verify(Data, signature, Certificate));
    }

    [Fact]
    public void Verify_WithAnotherCertificate_ReturnsFalse()
    {
        var signature = _signer.Sign(Data, Certificate);
        using var other = SigningCertificateProvider.CreateSelfSigned();

        Assert.False(_signer.Verify(Data, signature, other));
    }

    [Fact]
    public void Verify_WithPublicCertificateOnly_ReturnsTrue()
    {
        var signature = _signer.Sign(Data, Certificate);

        // Chỉ chứng thư công khai (DER), không còn khóa riêng: đúng thứ lưu trong bản ghi quyết định.
        using var publicOnly = X509CertificateLoader.LoadCertificate(Certificate.Export(X509ContentType.Cert));

        Assert.False(publicOnly.HasPrivateKey);
        Assert.True(_signer.Verify(Data, signature, publicOnly));
    }

    [Fact]
    public void Sign_WithPublicCertificateOnly_Throws()
    {
        using var publicOnly = X509CertificateLoader.LoadCertificate(Certificate.Export(X509ContentType.Cert));

        Assert.Throws<InvalidOperationException>(() => _signer.Sign(Data, publicOnly));
    }
}
