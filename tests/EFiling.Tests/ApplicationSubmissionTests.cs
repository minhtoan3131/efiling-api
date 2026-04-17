using System.Net;
using System.Net.Http.Json;
using EFiling.Api.Dtos;
using EFiling.Api.Entities;

namespace EFiling.Tests;

[Collection(ApiCollection.Name)]
public class ApplicationSubmissionTests : IAsyncLifetime
{
    private const string BaseUrl = "/api/applications";

    private readonly ApiFactory _factory;
    private HttpClient _owner = null!;
    private HttpClient _other = null!;

    public ApplicationSubmissionTests(ApiFactory factory)
    {
        _factory = factory;
    }

    public async Task InitializeAsync()
    {
        await _factory.ClearApplicationsAsync();
        await _factory.ClearCountersAsync();
        _owner = await _factory.CreateAuthenticatedClientAsync();
        _other = await _factory.CreateAuthenticatedClientAsync();
    }

    public Task DisposeAsync() => Task.CompletedTask;

    private static string ExpectedNumber(int sequence) => $"4-{DateTime.UtcNow.Year}-{sequence:D5}";

    [Fact]
    public async Task Submit_FirstApplication_GetsNumberAndMovesToPendingPayment()
    {
        var created = await CreateAsync(_owner, "Nop don");

        var response = await _owner.PostAsync($"{BaseUrl}/{created.Id}/submit", null);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var submitted = (await response.Content.ReadFromJsonAsync<ApplicationResponse>())!;
        Assert.Equal(ExpectedNumber(1), submitted.ApplicationNumber);
        Assert.Equal(ApplicationStatus.PendingPayment, submitted.Status);
        Assert.NotNull(submitted.SubmittedAt);
    }

    [Fact]
    public async Task Submit_SecondApplication_GetsNextNumber()
    {
        var first = await CreateAsync(_owner, "Don 1");
        var second = await CreateAsync(_other, "Don 2");

        var firstResult = await SubmitAsync(_owner, first.Id);
        var secondResult = await SubmitAsync(_other, second.Id);

        Assert.Equal(ExpectedNumber(1), firstResult.ApplicationNumber);
        Assert.Equal(ExpectedNumber(2), secondResult.ApplicationNumber);
    }

    [Fact]
    public async Task Submit_RecordsStatusHistory()
    {
        var created = await CreateAsync(_owner, "Co lich su");
        await SubmitAsync(_owner, created.Id);

        var response = await _owner.GetAsync($"{BaseUrl}/{created.Id}/history");
        var history = (await response.Content.ReadFromJsonAsync<List<StatusHistoryResponse>>())!;

        Assert.Equal(2, history.Count);
        Assert.Null(history[0].FromStatus);
        Assert.Equal(ApplicationStatus.Draft, history[0].ToStatus);
        Assert.Equal(ApplicationStatus.Draft, history[1].FromStatus);
        Assert.Equal(ApplicationStatus.PendingPayment, history[1].ToStatus);
    }

    [Fact]
    public async Task Submit_AlreadySubmitted_ReturnsConflictAndKeepsNumber()
    {
        var created = await CreateAsync(_owner, "Nop hai lan");
        var submitted = await SubmitAsync(_owner, created.Id);

        var again = await _owner.PostAsync($"{BaseUrl}/{created.Id}/submit", null);

        Assert.Equal(HttpStatusCode.Conflict, again.StatusCode);
        var stored = await _factory.FindApplicationAsync(created.Id);
        Assert.Equal(submitted.ApplicationNumber, stored!.ApplicationNumber);

        // Lần nộp bị từ chối không được làm tiêu hao số: đơn kế tiếp nhận số 2.
        var next = await CreateAsync(_other, "Don ke tiep");
        Assert.Equal(ExpectedNumber(2), (await SubmitAsync(_other, next.Id)).ApplicationNumber);
    }

    [Fact]
    public async Task Submit_ApplicationOfAnotherUser_ReturnsNotFound()
    {
        var created = await CreateAsync(_owner, "Cua nguoi khac");

        var response = await _other.PostAsync($"{BaseUrl}/{created.Id}/submit", null);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        var stored = await _factory.FindApplicationAsync(created.Id);
        Assert.Equal(ApplicationStatus.Draft, stored!.Status);
        Assert.Null(stored.ApplicationNumber);
    }

    [Fact]
    public async Task UpdateAndDelete_AfterSubmit_ReturnConflict()
    {
        var created = await CreateAsync(_owner, "Da nop");
        await SubmitAsync(_owner, created.Id);

        var update = await _owner.PutAsJsonAsync($"{BaseUrl}/{created.Id}", NewRequest("Sua sau khi nop"));
        var delete = await _owner.DeleteAsync($"{BaseUrl}/{created.Id}");

        Assert.Equal(HttpStatusCode.Conflict, update.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, delete.StatusCode);
    }

    [Fact]
    public async Task NextNumber_NewYear_RestartsFromOne()
    {
        var first2098 = await _factory.GenerateNumberAsync(2098);
        var second2098 = await _factory.GenerateNumberAsync(2098);
        var first2099 = await _factory.GenerateNumberAsync(2099);

        Assert.Equal("4-2098-00001", first2098);
        Assert.Equal("4-2098-00002", second2098);
        Assert.Equal("4-2099-00001", first2099);
    }

    [Fact]
    public async Task Submit_100ConcurrentRequests_GivesUniqueGaplessNumbers()
    {
        const int count = 100;
        var ids = new List<long>();
        for (var i = 0; i < count; i++)
        {
            ids.Add((await CreateAsync(_owner, $"Song song {i}")).Id);
        }

        // Phát đi cả 100 request cùng lúc.
        var responses = await Task.WhenAll(ids.Select(id => _owner.PostAsync($"{BaseUrl}/{id}/submit", null)));

        Assert.All(responses, r => Assert.Equal(HttpStatusCode.OK, r.StatusCode));
        var numbers = new List<string>();
        foreach (var response in responses)
        {
            var body = (await response.Content.ReadFromJsonAsync<ApplicationResponse>())!;
            numbers.Add(body.ApplicationNumber!);
        }

        Assert.Equal(count, numbers.Distinct().Count());
        Assert.Equal(count, await _factory.CountPaymentsAsync());
        var expected = Enumerable.Range(1, count).Select(ExpectedNumber).OrderBy(n => n);
        Assert.Equal(expected, numbers.OrderBy(n => n));
    }
    
    [Fact]
    public async Task Submit_CreatesPendingPaymentForTheApplication()
    {
        var created = await CreateAsync(_owner, "Co khoan phi");
        Assert.Null(await _factory.FindPaymentAsync(created.Id));

        var submitted = await SubmitAsync(_owner, created.Id);

        var payment = await _factory.FindPaymentAsync(created.Id);
        Assert.NotNull(payment);
        Assert.Equal(PaymentStatus.Pending, payment.Status);
        Assert.Equal(_factory.PaymentSettings.Fee, payment.Amount);
        Assert.Equal(submitted.ApplicationNumber, payment.PaymentCode);
        Assert.StartsWith("000201", payment.QrContent);
        Assert.Contains(submitted.ApplicationNumber!, payment.QrContent);
        Assert.Null(payment.BankTransactionId);
        Assert.Null(payment.PaidAt);
    }

    [Fact]
    public async Task Submit_AlreadySubmitted_KeepsTheSamePayment()
    {
        var created = await CreateAsync(_owner, "Nop hai lan");
        await SubmitAsync(_owner, created.Id);
        var before = await _factory.FindPaymentAsync(created.Id);

        var again = await _owner.PostAsync($"{BaseUrl}/{created.Id}/submit", null);

        Assert.Equal(HttpStatusCode.Conflict, again.StatusCode);
        var after = await _factory.FindPaymentAsync(created.Id);
        Assert.Equal(before!.Id, after!.Id);
        Assert.Equal(1, await _factory.CountPaymentsAsync());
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

    private static async Task<ApplicationResponse> SubmitAsync(HttpClient client, long id)
    {
        var response = await client.PostAsync($"{BaseUrl}/{id}/submit", null);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<ApplicationResponse>())!;
    }
}
