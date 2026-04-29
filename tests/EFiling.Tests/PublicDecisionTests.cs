using System.Net;
using System.Net.Http.Json;
using System.Security.Cryptography;
using EFiling.Api.Dtos;
using EFiling.Api.Entities;

namespace EFiling.Tests;

[Collection(ApiCollection.Name)]
public class PublicDecisionTests : IAsyncLifetime
{
    private const string ApplicationsUrl = "/api/applications";
    private const string ReviewUrl = "/api/review/applications";
    private const string PublicUrl = "/api/public/decisions";

    private readonly ApiFactory _factory;
    private HttpClient _citizen = null!;
    private HttpClient _officer = null!;
    private HttpClient _anonymous = null!;

    public PublicDecisionTests(ApiFactory factory)
    {
        _factory = factory;
    }

    public async Task InitializeAsync()
    {
        await _factory.ClearApplicationsAsync();
        await _factory.ClearCountersAsync();
        _citizen = await _factory.CreateAuthenticatedClientAsync();
        _officer = await _factory.CreateAuthenticatedClientAsync(UserRole.Officer);
        _anonymous = _factory.CreateClient();
    }

    public Task DisposeAsync() => Task.CompletedTask;

    [Fact]
    public async Task Pdf_ReturnsStoredBytesAsPdfFile()
    {
        var application = await CreateApprovedAsync();

        var response = await _anonymous.GetAsync($"{PublicUrl}/{application.ApplicationNumber}/pdf");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("application/pdf", response.Content.Headers.ContentType!.MediaType);
        Assert.Equal($"QD-{application.ApplicationNumber}.pdf", response.Content.Headers.ContentDisposition!.FileName);
        var stored = await _factory.FindDecisionAsync(application.Id);
        Assert.Equal(stored!.PdfContent, await response.Content.ReadAsByteArrayAsync());
    }

    [Fact]
    public async Task Verify_ApprovedApplication_ReturnsValid()
    {
        var application = await CreateApprovedAsync();

        var response = await _anonymous.GetAsync($"{PublicUrl}/{application.ApplicationNumber}/verify");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = (await response.Content.ReadFromJsonAsync<DecisionVerificationResponse>())!;
        var stored = (await _factory.FindDecisionAsync(application.Id))!;
        Assert.True(body.Valid);
        Assert.Equal(stored.FileHash, body.FileHash);
        Assert.Equal(stored.CertificateThumbprint, body.CertificateThumbprint);
        Assert.Contains("EFiling Development Signing", body.CertificateSubject);
        Assert.Equal("Chữ ký hợp lệ và nội dung file chưa bị thay đổi.", body.Message);
    }

    [Fact]
    public async Task Verify_AfterChangingOneByteOfPdf_ReturnsInvalid()
    {
        var application = await CreateApprovedAsync();
        await _factory.UpdateDecisionAsync(application.Id, d => d.PdfContent = WithOneByteChanged(d.PdfContent));

        var body = await VerifyAsync(application);

        Assert.False(body.Valid);
        Assert.Contains("không khớp mã băm", body.Message);
        Assert.Contains("Chữ ký không khớp", body.Message);
    }

    [Fact]
    public async Task Verify_WhenPdfAndHashAreBothReplaced_SignatureStillRejectsIt()
    {
        var application = await CreateApprovedAsync();
        await _factory.UpdateDecisionAsync(application.Id, d =>
        {
            d.PdfContent = WithOneByteChanged(d.PdfContent);
            d.FileHash = Convert.ToHexStringLower(SHA256.HashData(d.PdfContent));
        });

        var body = await VerifyAsync(application);

        Assert.False(body.Valid);
        Assert.DoesNotContain("mã băm", body.Message);
        Assert.Contains("Chữ ký không khớp", body.Message);
    }

    [Fact]
    public async Task Verify_AfterChangingOnlyTheStoredHash_ReturnsInvalid()
    {
        var application = await CreateApprovedAsync();
        await _factory.UpdateDecisionAsync(application.Id, d => d.FileHash = new string('0', 64));

        var body = await VerifyAsync(application);

        Assert.False(body.Valid);
        Assert.Contains("không khớp mã băm", body.Message);
        Assert.DoesNotContain("Chữ ký", body.Message);
    }

    [Fact]
    public async Task Verify_AfterChangingTheSignature_ReturnsInvalid()
    {
        var application = await CreateApprovedAsync();
        await _factory.UpdateDecisionAsync(application.Id, d =>
            d.Signature = (d.Signature[0] == 'A' ? 'B' : 'A') + d.Signature[1..]);

        var body = await VerifyAsync(application);

        Assert.False(body.Valid);
        Assert.Contains("Chữ ký không khớp", body.Message);
    }

    [Fact]
    public async Task Verify_WhenSignatureIsNotBase64_ReturnsInvalidInsteadOfError()
    {
        var application = await CreateApprovedAsync();
        await _factory.UpdateDecisionAsync(application.Id, d => d.Signature = "***");

        var body = await VerifyAsync(application);

        Assert.False(body.Valid);
        Assert.Contains("không đọc được", body.Message);
    }

    [Theory]
    [InlineData("pdf")]
    [InlineData("verify")]
    public async Task Decision_WhenApplicationIsNotApproved_ReturnsNotFound(string action)
    {
        var application = await CreateSubmittedAsync();

        var response = await _anonymous.GetAsync($"{PublicUrl}/{application.ApplicationNumber}/{action}");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Theory]
    [InlineData("pdf")]
    [InlineData("verify")]
    public async Task Decision_WhenNumberDoesNotExist_ReturnsNotFound(string action)
    {
        var response = await _anonymous.GetAsync($"{PublicUrl}/4-2026-99999/{action}");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    // Phải gán mảng mới: sửa tại chỗ thì thay đổi không được lưu.
    private static byte[] WithOneByteChanged(byte[] content)
    {
        var copy = (byte[])content.Clone();
        copy[copy.Length / 2] ^= 0x01;
        return copy;
    }

    private async Task<DecisionVerificationResponse> VerifyAsync(ApplicationResponse application)
    {
        var response = await _anonymous.GetAsync($"{PublicUrl}/{application.ApplicationNumber}/verify");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<DecisionVerificationResponse>())!;
    }

    private async Task<ApplicationResponse> CreateSubmittedAsync()
    {
        var created = await _citizen.PostAsJsonAsync(ApplicationsUrl, new ApplicationRequest
        {
            TrademarkName = "Cà phê Ánh Dương",
            Description = "Mô tả thử",
            NiceClasses = "30,43",
            ApplicantName = "Nguyễn Thị Mai",
            ApplicantAddress = "Hà Nội"
        });
        created.EnsureSuccessStatusCode();
        var id = (await created.Content.ReadFromJsonAsync<ApplicationResponse>())!.Id;

        var submitted = await _citizen.PostAsync($"{ApplicationsUrl}/{id}/submit", null);
        submitted.EnsureSuccessStatusCode();
        return (await submitted.Content.ReadFromJsonAsync<ApplicationResponse>())!;
    }

    private async Task<ApplicationResponse> CreateApprovedAsync()
    {
        var application = await CreateSubmittedAsync();
        await _factory.SetStatusAsync(application.Id, ApplicationStatus.Paid);
        var start = await _officer.PostAsync($"{ReviewUrl}/{application.Id}/start", null);
        start.EnsureSuccessStatusCode();
        var approve = await _officer.PostAsync($"{ReviewUrl}/{application.Id}/approve", null);
        approve.EnsureSuccessStatusCode();
        return application;
    }
}
