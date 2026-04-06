using System.Net;
using System.Net.Http.Json;
using EFiling.Api.Dtos;
using EFiling.Api.Entities;

namespace EFiling.Tests;

[Collection(ApiCollection.Name)]
public class ApplicationOwnershipTests : IAsyncLifetime
{
    private const string BaseUrl = "/api/applications";

    private readonly ApiFactory _factory;
    private HttpClient _owner = null!;
    private HttpClient _other = null!;

    public ApplicationOwnershipTests(ApiFactory factory)
    {
        _factory = factory;
    }

    // Chạy trước mỗi bài kiểm thử: bảng đơn trống và có hai công dân khác nhau.
    public async Task InitializeAsync()
    {
        await _factory.ClearApplicationsAsync();
        _owner = await _factory.CreateAuthenticatedClientAsync();
        _other = await _factory.CreateAuthenticatedClientAsync();
    }

    public Task DisposeAsync() => Task.CompletedTask;

    [Fact]
    public async Task GetById_ApplicationOfAnotherUser_ReturnsNotFound()
    {
        var created = await CreateAsync(_owner, "Cua nguoi khac");

        var response = await _other.GetAsync($"{BaseUrl}/{created.Id}");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task UpdateAndDelete_ApplicationOfAnotherUser_ReturnNotFoundAndKeepData()
    {
        var created = await CreateAsync(_owner, "Ten goc");

        var update = await _other.PutAsJsonAsync($"{BaseUrl}/{created.Id}", NewRequest("Bi sua"));
        var delete = await _other.DeleteAsync($"{BaseUrl}/{created.Id}");

        Assert.Equal(HttpStatusCode.NotFound, update.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, delete.StatusCode);
        var stored = await _factory.FindApplicationAsync(created.Id);
        Assert.NotNull(stored);
        Assert.Equal("Ten goc", stored.TrademarkName);
    }

    [Fact]
    public async Task List_ReturnsOnlyApplicationsOfCurrentUser()
    {
        await CreateAsync(_owner, "Cua A 1");
        await CreateAsync(_owner, "Cua A 2");
        await CreateAsync(_other, "Cua B");

        var ownerPage = await _owner.GetFromJsonAsync<PagedResult<ApplicationResponse>>(BaseUrl);
        var otherPage = await _other.GetFromJsonAsync<PagedResult<ApplicationResponse>>(BaseUrl);

        Assert.Equal(2, ownerPage!.TotalCount);
        Assert.Equal(1, otherPage!.TotalCount);
        Assert.Equal("Cua B", otherPage.Items[0].TrademarkName);
    }

    [Fact]
    public async Task Create_SetsOwnerToCurrentUser()
    {
        var created = await CreateAsync(_owner, "Co chu");

        var stored = await _factory.FindApplicationAsync(created.Id);

        Assert.NotNull(stored);
        Assert.True(stored.OwnerId > 0);
    }

    [Fact]
    public async Task Officer_CannotUseCitizenEndpoints_ReturnsForbidden()
    {
        var officer = await _factory.CreateAuthenticatedClientAsync(UserRole.Officer);

        var list = await officer.GetAsync(BaseUrl);
        var create = await officer.PostAsJsonAsync(BaseUrl, NewRequest("Chuyen vien tao"));

        Assert.Equal(HttpStatusCode.Forbidden, list.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, create.StatusCode);
    }

    private static ApplicationRequest NewRequest(string trademarkName) => new()
    {
        TrademarkName = trademarkName,
        Description = "Mô tả thử",
        NiceClasses = "9,35",
        ApplicantName = "Nguyễn Văn A",
        ApplicantAddress = "Hà Nội"
    };

    private static async Task<ApplicationResponse> CreateAsync(HttpClient client, string trademarkName)
    {
        var response = await client.PostAsJsonAsync(BaseUrl, NewRequest(trademarkName));
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<ApplicationResponse>())!;
    }
}
