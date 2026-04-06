using System.Net;
using System.Net.Http.Json;
using EFiling.Api.Dtos;
using EFiling.Api.Entities;
using Microsoft.AspNetCore.Mvc;

namespace EFiling.Tests;

[Collection(ApiCollection.Name)]
public class ApplicationsApiTests : IAsyncLifetime
{
    private const string BaseUrl = "/api/applications";

    private readonly ApiFactory _factory;
    private HttpClient _client = null!;

    public ApplicationsApiTests(ApiFactory factory)
    {
        _factory = factory;
    }

    // Chạy trước mỗi bài kiểm thử: bảng đơn trống và có một công dân mới đã đăng nhập.
    public async Task InitializeAsync()
    {
        await _factory.ClearApplicationsAsync();
        _client = await _factory.CreateAuthenticatedClientAsync();
    }

    public Task DisposeAsync() => Task.CompletedTask;

    [Fact]
    public async Task Create_ValidRequest_ReturnsCreatedDraft()
    {
        var response = await _client.PostAsJsonAsync(BaseUrl, NewRequest("Cà phê Phố Cổ"));

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var created = await response.Content.ReadFromJsonAsync<ApplicationResponse>();
        Assert.NotNull(created);
        Assert.True(created.Id > 0);
        Assert.Equal("Cà phê Phố Cổ", created.TrademarkName);
        Assert.Equal(ApplicationStatus.Draft, created.Status);
        Assert.EndsWith($"{BaseUrl}/{created.Id}", response.Headers.Location?.AbsolutePath);
    }

    [Fact]
    public async Task Create_InvalidRequest_ReturnsBadRequestWithFieldErrors()
    {
        var request = NewRequest("Nhan hieu");
        request.TrademarkName = "";
        request.NiceClasses = "9, 35";

        var response = await _client.PostAsJsonAsync(BaseUrl, request);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<ValidationProblemDetails>();
        Assert.NotNull(problem);
        Assert.Contains("TrademarkName", problem.Errors.Keys);
        Assert.Contains("NiceClasses", problem.Errors.Keys);
    }

    [Fact]
    public async Task GetById_ExistingApplication_ReturnsSameData()
    {
        var created = await CreateAsync("Nhan hieu A");

        var response = await _client.GetAsync($"{BaseUrl}/{created.Id}");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var loaded = await response.Content.ReadFromJsonAsync<ApplicationResponse>();
        Assert.NotNull(loaded);
        Assert.Equal(created.Id, loaded.Id);
        Assert.Equal("Nhan hieu A", loaded.TrademarkName);
    }

    [Fact]
    public async Task GetById_UnknownId_ReturnsNotFoundWithDetail()
    {
        var response = await _client.GetAsync($"{BaseUrl}/999999");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.NotNull(problem);
        Assert.Contains("999999", problem.Detail);
    }

    [Fact]
    public async Task Update_DraftApplication_ChangesDataAndSetsUpdatedAt()
    {
        var created = await CreateAsync("Ten cu");

        var response = await _client.PutAsJsonAsync($"{BaseUrl}/{created.Id}", NewRequest("Ten moi"));

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        var loaded = await _client.GetFromJsonAsync<ApplicationResponse>($"{BaseUrl}/{created.Id}");
        Assert.NotNull(loaded);
        Assert.Equal("Ten moi", loaded.TrademarkName);
        Assert.NotNull(loaded.UpdatedAt);
    }

    [Fact]
    public async Task UpdateAndDelete_NonDraftApplication_ReturnConflict()
    {
        var created = await CreateAsync("Da thanh toan");
        await _factory.SetStatusAsync(created.Id, ApplicationStatus.Paid);

        var update = await _client.PutAsJsonAsync($"{BaseUrl}/{created.Id}", NewRequest("Ten moi"));
        var delete = await _client.DeleteAsync($"{BaseUrl}/{created.Id}");

        Assert.Equal(HttpStatusCode.Conflict, update.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, delete.StatusCode);
        var stillThere = await _client.GetAsync($"{BaseUrl}/{created.Id}");
        Assert.Equal(HttpStatusCode.OK, stillThere.StatusCode);
    }

    [Fact]
    public async Task Delete_DraftApplication_RemovesIt()
    {
        var created = await CreateAsync("Se bi xoa");

        var delete = await _client.DeleteAsync($"{BaseUrl}/{created.Id}");
        var get = await _client.GetAsync($"{BaseUrl}/{created.Id}");

        Assert.Equal(HttpStatusCode.NoContent, delete.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, get.StatusCode);
    }

    [Fact]
    public async Task List_ReturnsNewestFirstWithPaging()
    {
        for (var i = 1; i <= 5; i++)
        {
            await CreateAsync($"Nhan hieu {i}");
        }

        var page1 = await GetPageAsync("?page=1&size=2");
        var page3 = await GetPageAsync("?page=3&size=2");

        Assert.Equal(5, page1.TotalCount);
        Assert.Equal(3, page1.TotalPages);
        Assert.Equal(["Nhan hieu 5", "Nhan hieu 4"], page1.Items.Select(a => a.TrademarkName));
        Assert.Equal(["Nhan hieu 1"], page3.Items.Select(a => a.TrademarkName));
    }

    [Fact]
    public async Task List_FilterByStatus_ReturnsOnlyMatchingApplications()
    {
        await CreateAsync("Nhap 1");
        await CreateAsync("Nhap 2");
        var paid = await CreateAsync("Da tra phi");
        await _factory.SetStatusAsync(paid.Id, ApplicationStatus.Paid);

        var paidPage = await GetPageAsync("?status=Paid");
        var draftPage = await GetPageAsync("?status=Draft");

        Assert.Equal(1, paidPage.TotalCount);
        Assert.Equal("Da tra phi", paidPage.Items[0].TrademarkName);
        Assert.Equal(2, draftPage.TotalCount);
    }

    [Fact]
    public async Task List_SizeAboveLimit_IsClampedTo50()
    {
        var page = await GetPageAsync("?size=500");

        Assert.Equal(50, page.Size);
    }

    [Fact]
    public async Task Endpoints_WithoutToken_ReturnUnauthorized()
    {
        var anonymous = _factory.CreateClient();

        var list = await anonymous.GetAsync(BaseUrl);
        var create = await anonymous.PostAsJsonAsync(BaseUrl, NewRequest("Chua dang nhap"));

        Assert.Equal(HttpStatusCode.Unauthorized, list.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, create.StatusCode);
    }

    [Fact]
    public async Task Endpoints_WithInvalidToken_ReturnUnauthorized()
    {
        var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Authorization =
            new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", "khong.phai.token");

        var response = await client.GetAsync(BaseUrl);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }
    
    private static ApplicationRequest NewRequest(string trademarkName) => new()
    {
        TrademarkName = trademarkName,
        Description = "Mô tả thử",
        NiceClasses = "9,35",
        ApplicantName = "Nguyễn Văn A",
        ApplicantAddress = "Hà Nội"
    };

    private async Task<ApplicationResponse> CreateAsync(string trademarkName)
    {
        var response = await _client.PostAsJsonAsync(BaseUrl, NewRequest(trademarkName));
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<ApplicationResponse>())!;
    }

    private async Task<PagedResult<ApplicationResponse>> GetPageAsync(string query)
    {
        var page = await _client.GetFromJsonAsync<PagedResult<ApplicationResponse>>(BaseUrl + query);
        return page!;
    }
}
