using System.Security.Cryptography.X509Certificates;

namespace EFiling.Api.Signing;

public interface IDigitalSigner
{
    byte[] Sign(byte[] data, X509Certificate2 certificate);

    bool Verify(byte[] data, byte[] signature, X509Certificate2 certificate);
}