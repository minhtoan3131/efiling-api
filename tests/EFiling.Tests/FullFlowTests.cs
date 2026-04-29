using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Cryptography;
using EFiling.Api.Dtos;
using EFiling.Api.Entities;
using EFiling.Api.Services;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace EFiling.Tests;

[Collection(ApiCollection.Name)]
public class FullFlowTests : IAsyncLifetime
{
    private const string Password = "MatKhau123";

    private readonly ApiFactory _factory;
    private HttpClient _citizen = null!;
    private HttpClient _officer = null!;
    private HttpClient _anonymous = null!;

    public FullFlowTests(ApiFactory factory)
    {
        _factory = factory;
    }

    public async Task InitializeAsync()
    {
        await _factory.ClearApplicationsAsync();
        await _factory.ClearCountersAsync();
        await _factory.ClearAuditLogsAsync();

        _anonymous = _factory.CreateClient();
        _citizen = await RegisterAndLoginAsync();
        _officer = await LoginSeededOfficerAsync();
    }

    public Task DisposeAsync() => Task.CompletedTask;

    [Fact]
    public async Task Approved_FlowFromSubmissionToVerifiedDecision()
    {
        var application = await CreateAndSubmitAsync();
        var number = application.ApplicationNumber!;

        var pending = await GetPaymentAsync(application.Id);
        Assert.Equal(PaymentStatus.Pending, pending.Status);
        Assert.Equal(_factory.PaymentSettings.Fee, pending.Amount);
        Assert.Equal(number, pending.PaymentCode);
        Assert.NotEmpty(pending.QrContent);

        var pay = await _citizen.PostAsync($"/api/dev/bank-simulator/{application.Id}/pay", null);
        Assert.Equal(HttpStatusCode.OK, pay.StatusCode);
        Assert.Equal(PaymentStatus.Paid, (await GetPaymentAsync(application.Id)).Status);
        Assert.Equal(ApplicationStatus.Paid, (await GetApplicationAsync(application.Id)).Status);

        await PostOkAsync(_officer, $"/api/review/applications/{application.Id}/start");
        await PostOkAsync(_officer, $"/api/review/applications/{application.Id}/approve");

        var lookup = (await _anonymous.GetFromJsonAsync<PublicApplicationResponse>($"/api/public/applications/{number}"))!;
        Assert.Equal(ApplicationStatus.Approved, lookup.Status);
        Assert.Equal($"QD-{number}", lookup.DecisionNumber);

        var pdf = await _anonymous.GetByteArrayAsync($"/api/public/decisions/{number}/pdf");
        var verification = (await _anonymous.GetFromJsonAsync<DecisionVerificationResponse>(
            $"/api/public/decisions/{number}/verify"))!;
        Assert.True(verification.Valid);
        Assert.Equal(Convert.ToHexStringLower(SHA256.HashData(pdf)), verification.FileHash);

        var history = await _citizen.GetFromJsonAsync<List<StatusHistoryResponse>>($"/api/applications/{application.Id}/history");
        Assert.Equal(
            [
                (null, ApplicationStatus.Draft),
                (ApplicationStatus.Draft, ApplicationStatus.PendingPayment),
                (ApplicationStatus.PendingPayment, ApplicationStatus.Paid),
                (ApplicationStatus.Paid, ApplicationStatus.UnderReview),
                (ApplicationStatus.UnderReview, ApplicationStatus.Approved)
            ],
            history!.Select(h => (h.FromStatus, h.ToStatus)));

        var logs = await _factory.GetAuditLogsAsync();
        Assert.Equal(
            [
                AuditActions.ApplicationCreated,
                AuditActions.ApplicationSubmitted,
                AuditActions.ReviewStarted,
                AuditActions.ApplicationApproved
            ],
            logs.Where(l => l.EntityType == AuditEntityTypes.Application && l.EntityId == application.Id)
                .Select(l => l.Action));
        Assert.Contains(logs, l => l.Action == AuditActions.PaymentReceived && l.EntityType == AuditEntityTypes.Payment);
    }

    [Fact]
    public async Task Rejected_FlowLeavesNoDecision()
    {
        var application = await CreateAndSubmitAsync();
        var number = application.ApplicationNumber!;
        await _citizen.PostAsync($"/api/dev/bank-simulator/{application.Id}/pay", null);
        await PostOkAsync(_officer, $"/api/review/applications/{application.Id}/start");

        var reject = await _officer.PostAsJsonAsync(
            $"/api/review/applications/{application.Id}/reject", new RejectRequest { Reason = "Trùng nhãn hiệu đã bảo hộ" });
        Assert.Equal(HttpStatusCode.OK, reject.StatusCode);

        var lookup = (await _anonymous.GetFromJsonAsync<PublicApplicationResponse>($"/api/public/applications/{number}"))!;
        Assert.Equal(ApplicationStatus.Rejected, lookup.Status);
        Assert.Null(lookup.DecisionNumber);
        Assert.Equal(HttpStatusCode.NotFound, (await _anonymous.GetAsync($"/api/public/decisions/{number}/pdf")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await _anonymous.GetAsync($"/api/public/decisions/{number}/verify")).StatusCode);
        Assert.Equal(0, await _factory.CountDecisionsAsync());
    }

    private async Task<HttpClient> RegisterAndLoginAsync()
    {
        var client = _factory.CreateClient();
        var email = $"flow-{Guid.NewGuid():N}@example.com";
        var register = await client.PostAsJsonAsync("/api/auth/register",
            new RegisterRequest { Email = email, Password = Password, FullName = "Nguyễn Thị Mai" });
        Assert.Equal(HttpStatusCode.Created, register.StatusCode);

        await LoginAsync(client, email, Password);
        return client;
    }

    private async Task<HttpClient> LoginSeededOfficerAsync()
    {
        var configuration = _factory.Services.GetRequiredService<IConfiguration>();
        var client = _factory.CreateClient();
        await LoginAsync(client, configuration["Seed:OfficerEmail"]!, configuration["Seed:OfficerPassword"]!);
        return client;
    }

    private static async Task LoginAsync(HttpClient client, string email, string password)
    {
        var login = await client.PostAsJsonAsync("/api/auth/login", new LoginRequest { Email = email, Password = password });
        login.EnsureSuccessStatusCode();
        var token = (await login.Content.ReadFromJsonAsync<TokenResponse>())!;
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token.AccessToken);
    }

    private async Task<ApplicationResponse> CreateAndSubmitAsync()
    {
        var created = await _citizen.PostAsJsonAsync("/api/applications", new ApplicationRequest
        {
            TrademarkName = "Cà phê Ánh Dương",
            Description = "Mô tả thử",
            NiceClasses = "30,43",
            ApplicantName = "Nguyễn Thị Mai",
            ApplicantAddress = "Hà Nội"
        });
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var id = (await created.Content.ReadFromJsonAsync<ApplicationResponse>())!.Id;

        var submitted = await _citizen.PostAsync($"/api/applications/{id}/submit", null);
        submitted.EnsureSuccessStatusCode();
        return (await submitted.Content.ReadFromJsonAsync<ApplicationResponse>())!;
    }

    private async Task<PaymentResponse> GetPaymentAsync(long id) =>
        (await _citizen.GetFromJsonAsync<PaymentResponse>($"/api/applications/{id}/payment"))!;

    private async Task<ApplicationResponse> GetApplicationAsync(long id) =>
        (await _citizen.GetFromJsonAsync<ApplicationResponse>($"/api/applications/{id}"))!;

    private static async Task PostOkAsync(HttpClient client, string url)
    {
        var response = await client.PostAsync(url, null);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }
}
