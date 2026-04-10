using System.Net;
using System.Net.Http.Json;
using EFiling.Api.Dtos;
using Microsoft.EntityFrameworkCore;

namespace EFiling.Tests;

[Collection(ApiCollection.Name)]
public class ApplicationConcurrencyTests : IAsyncLifetime
{
    private const string BaseUrl = "/api/applications";

    private readonly ApiFactory _factory;
    private HttpClient _client = null!;

    public ApplicationConcurrencyTests(ApiFactory factory)
    {
        _factory = factory;
    }

    public async Task InitializeAsync()
    {
        await _factory.ClearApplicationsAsync();
        await _factory.ClearCountersAsync();
        _client = await _factory.CreateAuthenticatedClientAsync();
    }

    public Task DisposeAsync() => Task.CompletedTask;

    [Fact]
    public async Task Save_WhenAnotherContextAlreadyChangedTheApplication_ThrowsConcurrencyException()
    {
        var created = await CreateAsync("Hai nguoi cung sua");

        // Hai "người dùng" cùng nạp một đơn (cùng Version).
        await using var first = _factory.CreateDbContext();
        await using var second = _factory.CreateDbContext();
        var byFirst = await first.Applications.SingleAsync(a => a.Id == created.Id);
        var bySecond = await second.Applications.SingleAsync(a => a.Id == created.Id);
        Assert.Equal(byFirst.Version, bySecond.Version);

        byFirst.TrademarkName = "Nguoi thu nhat sua";
        byFirst.Version++;
        await first.SaveChangesAsync();

        bySecond.TrademarkName = "Nguoi thu hai sua";
        bySecond.Version++;
        await Assert.ThrowsAsync<DbUpdateConcurrencyException>(() => second.SaveChangesAsync());

        var stored = await _factory.FindApplicationAsync(created.Id);
        Assert.Equal("Nguoi thu nhat sua", stored!.TrademarkName);
    }

    [Fact]
    public async Task Update_IncreasesVersion()
    {
        var created = await CreateAsync("Tang version");
        var before = (await _factory.FindApplicationAsync(created.Id))!.Version;

        var update = await _client.PutAsJsonAsync($"{BaseUrl}/{created.Id}", NewRequest("Da sua"));

        Assert.Equal(HttpStatusCode.NoContent, update.StatusCode);
        var after = (await _factory.FindApplicationAsync(created.Id))!.Version;
        Assert.Equal(before + 1, after);
    }

    [Fact]
    public async Task Submit_SameApplicationTwiceAtTheSameTime_OnlyOneSucceeds()
    {
        const int applications = 20;
        var ids = new List<long>();
        for (var i = 0; i < applications; i++)
        {
            ids.Add((await CreateAsync($"Nop dong thoi {i}")).Id);
        }

        // Mỗi đơn bị nộp hai lần cùng lúc.
        var calls = ids.SelectMany(id => new[] { id, id })
            .Select(id => _client.PostAsync($"{BaseUrl}/{id}/submit", null));
        var responses = await Task.WhenAll(calls);

        Assert.All(responses, r => Assert.Contains(r.StatusCode, new[] { HttpStatusCode.OK, HttpStatusCode.Conflict }));
        Assert.Equal(applications, responses.Count(r => r.StatusCode == HttpStatusCode.OK));

        // Dãy số phải liền nhau: lần nộp bị từ chối không làm mất số.
        var numbers = new List<string>();
        foreach (var id in ids)
        {
            numbers.Add((await _factory.FindApplicationAsync(id))!.ApplicationNumber!);
        }

        var year = DateTime.UtcNow.Year;
        var expected = Enumerable.Range(1, applications).Select(n => $"4-{year}-{n:D5}");
        Assert.Equal(expected, numbers.OrderBy(n => n));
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
}
