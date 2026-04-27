using System.Net;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using System.Text.RegularExpressions;
using EFiling.Api.Dtos;
using EFiling.Api.Entities;
using EFiling.Api.Services;
using EFiling.Api.Signing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace EFiling.Tests;

[Collection(ApiCollection.Name)]
public class DecisionIssuingTests : IAsyncLifetime
{
    private const string ApplicationsUrl = "/api/applications";
    private const string ReviewUrl = "/api/review/applications";

    private readonly ApiFactory _factory;
    private HttpClient _citizen = null!;
    private HttpClient _officer = null!;

    public DecisionIssuingTests(ApiFactory factory)
    {
        _factory = factory;
    }

    public async Task InitializeAsync()
    {
        await _factory.ClearApplicationsAsync();
        await _factory.ClearCountersAsync();
        await _factory.ClearAuditLogsAsync();
        _citizen = await _factory.CreateAuthenticatedClientAsync();
        _officer = await _factory.CreateAuthenticatedClientAsync(UserRole.Officer);
    }

    public Task DisposeAsync() => Task.CompletedTask;

    [Fact]
    public async Task Approve_CreatesExactlyOneDecisionWithNumberFromApplicationNumber()
    {
        var application = await CreateUnderReviewApplicationAsync();

        var response = await _officer.PostAsync($"{ReviewUrl}/{application.Id}/approve", null);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(1, await _factory.CountDecisionsAsync());
        var decision = await _factory.FindDecisionAsync(application.Id);
        Assert.Equal($"QD-{application.ApplicationNumber}", decision!.DecisionNumber);
        Assert.Matches(new Regex(@"^QD-4-\d{4}-\d{5}$"), decision.DecisionNumber);
        Assert.Equal("%PDF-", Encoding.ASCII.GetString(decision.PdfContent, 0, 5));
    }

    [Fact]
    public async Task Approve_StoresSha256OfThePdf()
    {
        var application = await CreateUnderReviewApplicationAsync();

        await _officer.PostAsync($"{ReviewUrl}/{application.Id}/approve", null);

        var decision = (await _factory.FindDecisionAsync(application.Id))!;
        Assert.Equal(Convert.ToHexStringLower(SHA256.HashData(decision.PdfContent)), decision.FileHash);
    }

    [Fact]
    public async Task Approve_SignatureVerifiesWithCertificateStoredInTheRecord()
    {
        var application = await CreateUnderReviewApplicationAsync();

        await _officer.PostAsync($"{ReviewUrl}/{application.Id}/approve", null);

        var decision = (await _factory.FindDecisionAsync(application.Id))!;
        using var certificate = X509CertificateLoader.LoadCertificate(Convert.FromBase64String(decision.Certificate));
        var signature = Convert.FromBase64String(decision.Signature);
        var signer = new DigitalSigner();

        Assert.False(certificate.HasPrivateKey);
        Assert.Equal(certificate.Thumbprint, decision.CertificateThumbprint);
        Assert.True(signer.Verify(decision.PdfContent, signature, certificate));

        var tampered = (byte[])decision.PdfContent.Clone();
        tampered[tampered.Length / 2] ^= 0x01;
        Assert.False(signer.Verify(tampered, signature, certificate));
    }

    [Fact]
    public async Task Reject_CreatesNoDecision()
    {
        var application = await CreateUnderReviewApplicationAsync();

        var response = await _officer.PostAsJsonAsync(
            $"{ReviewUrl}/{application.Id}/reject", new RejectRequest { Reason = "Trùng nhãn hiệu đã bảo hộ" });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Null(await _factory.FindDecisionAsync(application.Id));
    }

    [Fact]
    public async Task Approve_Twice_ReturnsConflictAndKeepsOneDecision()
    {
        var application = await CreateUnderReviewApplicationAsync();
        await _officer.PostAsync($"{ReviewUrl}/{application.Id}/approve", null);
        var first = await _factory.FindDecisionAsync(application.Id);

        var second = await _officer.PostAsync($"{ReviewUrl}/{application.Id}/approve", null);

        Assert.Equal(HttpStatusCode.Conflict, second.StatusCode);
        Assert.Equal(1, await _factory.CountDecisionsAsync());
        var after = await _factory.FindDecisionAsync(application.Id);
        Assert.Equal(first!.PdfContent, after!.PdfContent);
    }

    [Fact]
    public async Task Approve_WhenNotUnderReview_ReturnsConflictAndCreatesNoDecision()
    {
        var application = await CreateAsync();
        await SubmitAsync(application.Id);
        await _factory.SetStatusAsync(application.Id, ApplicationStatus.Paid);

        var response = await _officer.PostAsync($"{ReviewUrl}/{application.Id}/approve", null);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal(0, await _factory.CountDecisionsAsync());
    }

    [Fact]
    public async Task Approve_WhenSigningFails_RollsBackEverything()
    {
        var application = await CreateUnderReviewApplicationAsync();
        await _factory.ClearAuditLogsAsync();
        var historyBefore = await _factory.CountHistoryAsync(application.Id);

        await using var failing = _factory.WithWebHostBuilder(builder =>
            builder.ConfigureTestServices(services =>
            {
                services.RemoveAll<IDigitalSigner>();
                services.AddSingleton<IDigitalSigner, FailingSigner>();
            }));
        var client = failing.CreateClient();
        client.DefaultRequestHeaders.Authorization = _officer.DefaultRequestHeaders.Authorization;

        var response = await client.PostAsync($"{ReviewUrl}/{application.Id}/approve", null);

        Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);
        var stored = await _factory.FindApplicationAsync(application.Id);
        Assert.Equal(ApplicationStatus.UnderReview, stored!.Status);
        Assert.Null(await _factory.FindDecisionAsync(application.Id));
        Assert.Equal(historyBefore, await _factory.CountHistoryAsync(application.Id));
        Assert.DoesNotContain(await _factory.GetAuditLogsAsync(), l => l.Action == AuditActions.ApplicationApproved);
    }

    private async Task<ApplicationResponse> CreateUnderReviewApplicationAsync()
    {
        var application = await CreateAsync();
        var submitted = await SubmitAsync(application.Id);
        await _factory.SetStatusAsync(application.Id, ApplicationStatus.Paid);

        var start = await _officer.PostAsync($"{ReviewUrl}/{application.Id}/start", null);
        start.EnsureSuccessStatusCode();
        return submitted;
    }

    private async Task<ApplicationResponse> CreateAsync()
    {
        var response = await _citizen.PostAsJsonAsync(ApplicationsUrl, new ApplicationRequest
        {
            TrademarkName = "Cà phê Ánh Dương",
            Description = "Mô tả thử",
            NiceClasses = "30,43",
            ApplicantName = "Nguyễn Thị Mai",
            ApplicantAddress = "Hà Nội"
        });
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<ApplicationResponse>())!;
    }

    private async Task<ApplicationResponse> SubmitAsync(long id)
    {
        var response = await _citizen.PostAsync($"{ApplicationsUrl}/{id}/submit", null);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<ApplicationResponse>())!;
    }

    private sealed class FailingSigner : IDigitalSigner
    {
        public byte[] Sign(byte[] data, X509Certificate2 certificate) =>
            throw new InvalidOperationException("Không ký được.");

        public bool Verify(byte[] data, byte[] signature, X509Certificate2 certificate) => false;
    }
}
