using EFiling.Api.Signing;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;

namespace EFiling.Tests;

public sealed class SigningCertificateProviderTests : IDisposable
{
    private const string Password = "mat-khau-thu-nghiem";

    private readonly string _folder = Path.Combine(Path.GetTempPath(), $"efiling-sign-{Guid.NewGuid():N}");

    public SigningCertificateProviderTests()
    {
        Directory.CreateDirectory(_folder);
    }

    public void Dispose() => Directory.Delete(_folder, recursive: true);

    [Fact]
    public void Development_WithoutFile_CreatesCertificateAndReusesItNextTime()
    {
        var first = CreateProvider(Environments.Development);
        var second = CreateProvider(Environments.Development);

        Assert.True(File.Exists(Path.Combine(_folder, ".local", "signing.pfx")));
        Assert.True(first.Certificate.HasPrivateKey);
        Assert.Equal(first.Certificate.Thumbprint, second.Certificate.Thumbprint);
    }

    [Fact]
    public void Production_WithoutFile_Throws()
    {
        Assert.Throws<InvalidOperationException>(() => CreateProvider(Environments.Production));
        Assert.False(Directory.Exists(Path.Combine(_folder, ".local")));
    }

    private SigningCertificateProvider CreateProvider(string environmentName)
    {
        var options = Options.Create(new SigningOptions
        {
            CertificatePath = ".local/signing.pfx",
            CertificatePassword = Password
        });
        return new SigningCertificateProvider(options, new FakeEnvironment(environmentName, _folder));
    }

    private sealed class FakeEnvironment(string environmentName, string contentRootPath) : IHostEnvironment
    {
        public string EnvironmentName { get; set; } = environmentName;
        public string ApplicationName { get; set; } = "EFiling.Tests";
        public string ContentRootPath { get; set; } = contentRootPath;
        public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
    }
}
