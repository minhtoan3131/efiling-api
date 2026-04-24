using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using Microsoft.Extensions.Options;

namespace EFiling.Api.Signing;

/// <summary>
/// Nạp chứng thư ký từ file PFX. Ở Development, chưa có file thì tự sinh chứng thư tự ký.
/// </summary>
public class SigningCertificateProvider
{
    public SigningCertificateProvider(IOptions<SigningOptions> options, IHostEnvironment environment)
    {
        var settings = options.Value;
        var path = Path.GetFullPath(settings.CertificatePath, environment.ContentRootPath);

        if (!File.Exists(path))
        {
            if (!environment.IsDevelopment())
            {
                throw new InvalidOperationException($"Không tìm thấy chứng thư ký số tại '{path}'.");
            }

            WriteSelfSigned(path, settings.CertificatePassword);
        }

        Certificate = X509CertificateLoader.LoadPkcs12FromFile(path, settings.CertificatePassword);
    }

    /// <summary>Chứng thư kèm khóa riêng, dùng để ký.</summary>
    public X509Certificate2 Certificate { get; }

    public static X509Certificate2 CreateSelfSigned()
    {
        using var rsa = RSA.Create(2048);
        var request = new CertificateRequest(
            "CN=EFiling Development Signing", rsa, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
        request.CertificateExtensions.Add(new X509KeyUsageExtension(
            X509KeyUsageFlags.DigitalSignature | X509KeyUsageFlags.NonRepudiation, critical: true));

        var now = DateTimeOffset.UtcNow;
        return request.CreateSelfSigned(now.AddMinutes(-5), now.AddYears(5));
    }

    private static void WriteSelfSigned(string path, string password)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);

        using var certificate = CreateSelfSigned();
        File.WriteAllBytes(path, certificate.Export(X509ContentType.Pfx, password));

        // File chứa khóa riêng: chỉ chủ sở hữu được đọc.
        if (!OperatingSystem.IsWindows())
        {
            File.SetUnixFileMode(path, UnixFileMode.UserRead | UnixFileMode.UserWrite);
        }
    }
}
