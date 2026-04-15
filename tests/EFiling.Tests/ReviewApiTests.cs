using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using EFiling.Api.Dtos;
using EFiling.Api.Entities;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace EFiling.Tests;

[Collection(ApiCollection.Name)]
public class ReviewApiTests : IAsyncLifetime
{
    private const string ReviewUrl = "/api/review/applications";
    private const string ApplicationsUrl = "/api/applications";

    private readonly ApiFactory _factory;
    private HttpClient _citizen = null!;
    private HttpClient _officer = null!;

    public ReviewApiTests(ApiFactory factory)
    {
        _factory = factory;
    }

    public async Task InitializeAsync()
    {
        await _factory.ClearApplicationsAsync();
        await _factory.ClearCountersAsync();
        _citizen = await _factory.CreateAuthenticatedClientAsync();
        _officer = await _factory.CreateAuthenticatedClientAsync(UserRole.Officer);
    }

    public Task DisposeAsync() => Task.CompletedTask;

    [Fact]
    public async Task FullFlow_SubmitPayStartApprove_RecordsEveryStep()
    {
        var id = await CreatePaidApplicationAsync("Luong day du");

        var start = await _officer.PostAsync($"{ReviewUrl}/{id}/start", null);
        var approve = await _officer.PostAsync($"{ReviewUrl}/{id}/approve", null);

        Assert.Equal(HttpStatusCode.OK, start.StatusCode);
        Assert.Equal(HttpStatusCode.OK, approve.StatusCode);
        var approved = (await approve.Content.ReadFromJsonAsync<ApplicationResponse>())!;
        Assert.Equal(ApplicationStatus.Approved, approved.Status);

        // Bước Paid do SetStatusAsync đặt thẳng trong database nên không có dòng lịch sử riêng.
        var history = await GetHistoryAsync(id);
        Assert.Equal(
            [
                (null, ApplicationStatus.Draft),
                (ApplicationStatus.Draft, ApplicationStatus.PendingPayment),
                (ApplicationStatus.Paid, ApplicationStatus.UnderReview),
                (ApplicationStatus.UnderReview, ApplicationStatus.Approved)
            ],
            history.Select(h => (h.FromStatus, h.ToStatus)));
    }

    [Fact]
    public async Task Approve_WithNote_StoresNoteInHistory()
    {
        var id = await CreateUnderReviewApplicationAsync("Co ghi chu");

        var response = await _officer.PostAsJsonAsync($"{ReviewUrl}/{id}/approve", new ApproveRequest { Note = "Dat yeu cau" });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("Dat yeu cau", (await GetHistoryAsync(id)).Last().Note);
    }

    [Fact]
    public async Task Reject_WithReason_StoresReasonAndCitizenCanSeeIt()
    {
        var id = await CreateUnderReviewApplicationAsync("Bi tu choi");

        var response = await _officer.PostAsJsonAsync($"{ReviewUrl}/{id}/reject", new RejectRequest { Reason = "Trung nhan hieu da ho tro" });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var last = (await GetHistoryAsync(id)).Last();
        Assert.Equal(ApplicationStatus.Rejected, last.ToStatus);
        Assert.Equal("Trung nhan hieu da ho tro", last.Note);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task Reject_WithoutReason_ReturnsBadRequest(string reason)
    {
        var id = await CreateUnderReviewApplicationAsync("Khong ly do");

        var response = await _officer.PostAsJsonAsync($"{ReviewUrl}/{id}/reject", new RejectRequest { Reason = reason });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(ApplicationStatus.UnderReview, (await _factory.FindApplicationAsync(id))!.Status);
    }

    [Fact]
    public async Task Reject_ReasonTooLong_ReturnsBadRequest()
    {
        var id = await CreateUnderReviewApplicationAsync("Ly do dai");

        var response = await _officer.PostAsJsonAsync($"{ReviewUrl}/{id}/reject", new RejectRequest { Reason = new string('x', 501) });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Approve_ApplicationNotUnderReview_ReturnsConflict()
    {
        var id = await CreatePaidApplicationAsync("Chua tham dinh");

        var response = await _officer.PostAsync($"{ReviewUrl}/{id}/approve", null);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal(ApplicationStatus.Paid, (await _factory.FindApplicationAsync(id))!.Status);
    }

    [Fact]
    public async Task Start_ApplicationNotPaid_ReturnsConflict()
    {
        var created = await CreateAsync("Chua thanh toan");
        await SubmitAsync(created.Id);

        var response = await _officer.PostAsync($"{ReviewUrl}/{created.Id}/start", null);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task Start_AlreadyUnderReview_ReturnsConflict()
    {
        var id = await CreateUnderReviewApplicationAsync("Bat dau hai lan");

        var response = await _officer.PostAsync($"{ReviewUrl}/{id}/start", null);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task Officer_CannotSeeDraftApplications()
    {
        var draft = await CreateAsync("Con la don nhap");
        var submitted = await CreateAsync("Da nop");
        await SubmitAsync(submitted.Id);

        var list = await _officer.GetFromJsonAsync<PagedResult<ApplicationResponse>>(ReviewUrl);
        var start = await _officer.PostAsync($"{ReviewUrl}/{draft.Id}/start", null);

        Assert.Equal([submitted.Id], list!.Items.Select(a => a.Id));
        Assert.Equal(HttpStatusCode.NotFound, start.StatusCode);
    }

    [Fact]
    public async Task Queue_ListsOldestFirstAndFiltersByStatus()
    {
        var first = await CreateAsync("Nop truoc");
        var second = await CreateAsync("Nop sau");
        await SubmitAsync(first.Id);
        await SubmitAsync(second.Id);
        await _factory.SetStatusAsync(second.Id, ApplicationStatus.Paid);

        var all = await _officer.GetFromJsonAsync<PagedResult<ApplicationResponse>>(ReviewUrl);
        var paid = await _officer.GetFromJsonAsync<PagedResult<ApplicationResponse>>($"{ReviewUrl}?status=Paid");

        Assert.Equal([first.Id, second.Id], all!.Items.Select(a => a.Id));
        Assert.Equal([second.Id], paid!.Items.Select(a => a.Id));
        Assert.Equal(1, paid.TotalCount);
    }

    [Fact]
    public async Task ReviewEndpoints_AsCitizen_ReturnForbidden()
    {
        var id = await CreatePaidApplicationAsync("Cong dan goi nham");

        var list = await _citizen.GetAsync(ReviewUrl);
        var start = await _citizen.PostAsync($"{ReviewUrl}/{id}/start", null);

        Assert.Equal(HttpStatusCode.Forbidden, list.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, start.StatusCode);
    }

    [Fact]
    public async Task ReviewEndpoints_WithoutToken_ReturnUnauthorized()
    {
        var response = await _factory.CreateClient().GetAsync(ReviewUrl);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task SeededOfficer_CanLoginAndOpenQueue()
    {
        var configuration = _factory.Services.GetRequiredService<IConfiguration>();
        var client = _factory.CreateClient();

        var login = await client.PostAsJsonAsync("/api/auth/login", new LoginRequest
        {
            Email = configuration["Seed:OfficerEmail"]!,
            Password = configuration["Seed:OfficerPassword"]!
        });
        login.EnsureSuccessStatusCode();
        var token = (await login.Content.ReadFromJsonAsync<TokenResponse>())!;
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token.AccessToken);

        var queue = await client.GetAsync(ReviewUrl);

        Assert.Equal(HttpStatusCode.OK, queue.StatusCode);
    }

    private async Task<long> CreatePaidApplicationAsync(string trademarkName)
    {
        var created = await CreateAsync(trademarkName);
        await SubmitAsync(created.Id);
        await _factory.SetStatusAsync(created.Id, ApplicationStatus.Paid);
        return created.Id;
    }

    private async Task<long> CreateUnderReviewApplicationAsync(string trademarkName)
    {
        var id = await CreatePaidApplicationAsync(trademarkName);
        var start = await _officer.PostAsync($"{ReviewUrl}/{id}/start", null);
        start.EnsureSuccessStatusCode();
        return id;
    }

    private async Task<ApplicationResponse> CreateAsync(string trademarkName)
    {
        var response = await _citizen.PostAsJsonAsync(ApplicationsUrl, new ApplicationRequest
        {
            TrademarkName = trademarkName,
            Description = "Mô tả thử",
            NiceClasses = "9,35",
            ApplicantName = "Nguyễn Văn A",
            ApplicantAddress = "Hà Nội"
        });
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<ApplicationResponse>())!;
    }

    private async Task SubmitAsync(long id)
    {
        var response = await _citizen.PostAsync($"{ApplicationsUrl}/{id}/submit", null);
        response.EnsureSuccessStatusCode();
    }

    private async Task<List<StatusHistoryResponse>> GetHistoryAsync(long id)
    {
        return (await _citizen.GetFromJsonAsync<List<StatusHistoryResponse>>($"{ApplicationsUrl}/{id}/history"))!;
    }
}
