using System.Net;
using System.Net.Http.Json;
using EFiling.Api.Dtos;
using EFiling.Api.Entities;

namespace EFiling.Tests;

[Collection(ApiCollection.Name)]
public class ApplicationHistoryTests : IAsyncLifetime
{
    private const string BaseUrl = "/api/applications";

    private readonly ApiFactory _factory;
    private HttpClient _owner = null!;
    private HttpClient _other = null!;

    public ApplicationHistoryTests(ApiFactory factory)
    {
        _factory = factory;
    }

    public async Task InitializeAsync()
    {
        await _factory.ClearApplicationsAsync();
        _owner = await _factory.CreateAuthenticatedClientAsync();
        _other = await _factory.CreateAuthenticatedClientAsync();
    }

    public Task DisposeAsync() => Task.CompletedTask;

    [Fact]
    public async Task Create_RecordsInitialHistoryEntry()
    {
        var created = await CreateAsync(_owner, "Co lich su");

        var history = await GetHistoryAsync(_owner, created.Id);

        var entry = Assert.Single(history);
        Assert.Null(entry.FromStatus);
        Assert.Equal(ApplicationStatus.Draft, entry.ToStatus);
    }

    [Fact]
    public async Task GetHistory_ApplicationOfAnotherUser_ReturnsNotFound()
    {
        var created = await CreateAsync(_owner, "Cua nguoi khac");

        var response = await _other.GetAsync($"{BaseUrl}/{created.Id}/history");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Delete_DraftApplication_AlsoRemovesItsHistory()
    {
        var created = await CreateAsync(_owner, "Se bi xoa");

        var delete = await _owner.DeleteAsync($"{BaseUrl}/{created.Id}");

        Assert.Equal(HttpStatusCode.NoContent, delete.StatusCode);
        Assert.Equal(0, await _factory.CountHistoryAsync(created.Id));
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

    private static async Task<List<StatusHistoryResponse>> GetHistoryAsync(HttpClient client, long id)
    {
        var response = await client.GetAsync($"{BaseUrl}/{id}/history");
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<List<StatusHistoryResponse>>())!;
    }
}
