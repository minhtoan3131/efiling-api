using System.Text;
using EFiling.Api.Security;

namespace EFiling.Tests;

/// <summary>
/// Kiểm thử chữ ký HMAC của webhook.
/// </summary>
public class WebhookSignatureTests
{
    private const string Secret = "bi-mat-dung-chung-de-thu";

    private static readonly byte[] Body = Encoding.UTF8.GetBytes("{\"transactionId\":\"T1\",\"amount\":1000000}");

    [Fact]
    public void Compute_MatchesPublishedHmacSha256TestVector()
    {
        // Ca thử số 2 trong RFC 4231.
        var signature = WebhookSignature.Compute(Encoding.UTF8.GetBytes("what do ya want for nothing?"), "Jefe");

        Assert.Equal("sha256=5bdcc146bf60754e6a042426089575c75a003f089d2739839dec58b964ec3843", signature);
    }

    [Fact]
    public void IsValid_CorrectSignature_ReturnsTrue()
    {
        var signature = WebhookSignature.Compute(Body, Secret);

        Assert.True(WebhookSignature.IsValid(Body, signature, Secret));
    }

    [Fact]
    public void IsValid_UpperCaseSignature_ReturnsTrue()
    {
        var signature = WebhookSignature.Compute(Body, Secret).ToUpperInvariant();

        Assert.True(WebhookSignature.IsValid(Body, signature, Secret));
    }

    [Fact]
    public void IsValid_BodyChangedByOneByte_ReturnsFalse()
    {
        var signature = WebhookSignature.Compute(Body, Secret);
        var tampered = (byte[])Body.Clone();
        tampered[^2] ^= 0x01;

        Assert.False(WebhookSignature.IsValid(tampered, signature, Secret));
    }

    [Fact]
    public void IsValid_SignedWithAnotherSecret_ReturnsFalse()
    {
        var signature = WebhookSignature.Compute(Body, "bi-mat-khac-hoan-toan");

        Assert.False(WebhookSignature.IsValid(Body, signature, Secret));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("sha256=")]
    [InlineData("sha256=khong-phai-hex")]
    public void IsValid_MissingOrMalformedSignature_ReturnsFalse(string? signature)
    {
        Assert.False(WebhookSignature.IsValid(Body, signature, Secret));
    }

    [Fact]
    public void IsValid_SignatureWithoutPrefix_ReturnsFalse()
    {
        var withoutPrefix = WebhookSignature.Compute(Body, Secret)["sha256=".Length..];

        Assert.False(WebhookSignature.IsValid(Body, withoutPrefix, Secret));
    }
}
