using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using EFiling.Api.Dtos;
using EFiling.Api.Entities;

namespace EFiling.Tests;

[Collection(ApiCollection.Name)]
public class PublicLookupTests : IAsyncLifetime
{
    private const string ApplicationsUrl = "/api/applications";
    private const string ReviewUrl = "/api/review/applications";
    private const string PublicUrl = "/api/public/applications";

    private readonly ApiFactory _factory;
    private HttpClient _citizen = null!;
    private HttpClient _officer = null!;
    private HttpClient _anonymous = null!;

    public PublicLookupTests(ApiFactory factory)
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
    public async Task Get_SubmittedApplication_ReturnsPublicFieldsWithoutToken()
    {
        var application = await CreateSubmittedAsync();

        var response = await _anonymous.GetAsync($"{PublicUrl}/{application.ApplicationNumber}");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = (await response.Content.ReadFromJsonAsync<PublicApplicationResponse>())!;
        Assert.Equal(application.ApplicationNumber, body.ApplicationNumber);
        Assert.Equal("Cà phê Ánh Dương", body.TrademarkName);
        Assert.Equal("30,43", body.NiceClasses);
        Assert.Equal(ApplicationStatus.PendingPayment, body.Status);
        Assert.NotNull(body.SubmittedAt);
        Assert.Null(body.DecisionNumber);
        Assert.Null(body.DecisionSignedAt);
    }

    [Fact]
    public async Task Get_ReturnsOnlyPublicFields()
    {
        var application = await CreateSubmittedAsync();

        var json = await _anonymous.GetStringAsync($"{PublicUrl}/{application.ApplicationNumber}");

        using var document = JsonDocument.Parse(json);
        var names = document.RootElement.EnumerateObject().Select(p => p.Name).Order().ToList();
        Assert.Equal(
            ["applicationNumber", "decisionNumber", "decisionSignedAt", "niceClasses", "status", "submittedAt", "trademarkName"],
            names);
        Assert.DoesNotContain("Nguyễn Thị Mai", json);
        Assert.DoesNotContain("Hà Nội", json);
    }

    [Fact]
    public async Task Get_ApprovedApplication_IncludesDecisionNumberAndSignedAt()
    {
        var application = await CreateSubmittedAsync();
        await ApproveAsync(application.Id);

        var body = await _anonymous.GetFromJsonAsync<PublicApplicationResponse>(
            $"{PublicUrl}/{application.ApplicationNumber}");

        Assert.Equal(ApplicationStatus.Approved, body!.Status);
        Assert.Equal($"QD-{application.ApplicationNumber}", body.DecisionNumber);
        Assert.NotNull(body.DecisionSignedAt);
    }

    [Fact]
    public async Task Get_RejectedApplication_DoesNotRevealReason()
    {
        var application = await CreateSubmittedAsync();
        await StartReviewAsync(application.Id);
        var reject = await _officer.PostAsJsonAsync(
            $"{ReviewUrl}/{application.Id}/reject", new RejectRequest { Reason = "Lý do chỉ dành cho nội bộ" });
        reject.EnsureSuccessStatusCode();

        var json = await _anonymous.GetStringAsync($"{PublicUrl}/{application.ApplicationNumber}");

        Assert.Contains("Rejected", json);
        Assert.DoesNotContain("nội bộ", json);
    }

    [Theory]
    [InlineData("4-2026-99999")]
    [InlineData("khong-phai-so-don")]
    [InlineData("4-2026-00001'%20OR%20'1'='1")]
    public async Task Get_UnknownOrMalformedNumber_ReturnsNotFound(string number)
    {
        await CreateSubmittedAsync();

        var response = await _anonymous.GetAsync($"{PublicUrl}/{number}");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Get_BlankNumber_ReturnsBadRequest()
    {
        await CreateAsync();

        var response = await _anonymous.GetAsync($"{PublicUrl}/%20");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Get_DraftApplication_ReturnsNotFound()
    {
        var draft = await CreateAsync();

        var byId = await _anonymous.GetAsync($"{PublicUrl}/{draft.Id}");
        var byName = await _anonymous.GetAsync($"{PublicUrl}/{Uri.EscapeDataString(draft.TrademarkName)}");

        Assert.Null(draft.ApplicationNumber);
        Assert.Equal(HttpStatusCode.NotFound, byId.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, byName.StatusCode);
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

    private async Task<ApplicationResponse> CreateSubmittedAsync()
    {
        var created = await CreateAsync();
        var response = await _citizen.PostAsync($"{ApplicationsUrl}/{created.Id}/submit", null);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<ApplicationResponse>())!;
    }

    private async Task StartReviewAsync(long id)
    {
        await _factory.SetStatusAsync(id, ApplicationStatus.Paid);
        var start = await _officer.PostAsync($"{ReviewUrl}/{id}/start", null);
        start.EnsureSuccessStatusCode();
    }

    private async Task ApproveAsync(long id)
    {
        await StartReviewAsync(id);
        var approve = await _officer.PostAsync($"{ReviewUrl}/{id}/approve", null);
        approve.EnsureSuccessStatusCode();
    }
}
