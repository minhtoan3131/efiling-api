using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using EFiling.Api.Dtos;
using EFiling.Api.Entities;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace EFiling.Tests;

[Collection(ApiCollection.Name)]
public class DevBankSimulatorTests : IAsyncLifetime
{
    private const string ApplicationsUrl = "/api/applications";

    private readonly ApiFactory _factory;
    private HttpClient _owner = null!;

    public DevBankSimulatorTests(ApiFactory factory)
    {
        _factory = factory;
    }

    public async Task InitializeAsync()
    {
        await _factory.ClearApplicationsAsync();
        await _factory.ClearCountersAsync();
        _owner = await _factory.CreateAuthenticatedClientAsync();
    }

    public Task DisposeAsync() => Task.CompletedTask;

    [Fact]
    public async Task Pay_PendingApplication_MarksItAsPaid()
    {
        var application = await CreateAndSubmitAsync();

        var response = await _owner.PostAsJsonAsync($"{PayUrl(application.Id)}", new SimulatedPaymentRequest());

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = (await response.Content.ReadFromJsonAsync<BankWebhookResponse>())!;
        Assert.Equal(BankWebhookResponse.Confirmed, body.Result);
        var stored = await _factory.FindApplicationAsync(application.Id);
        Assert.Equal(ApplicationStatus.Paid, stored!.Status);
        var payment = await _factory.FindPaymentAsync(application.Id);
        Assert.Equal($"SIM-{application.Id}", payment!.BankTransactionId);
    }

    [Fact]
    public async Task Pay_WithoutBody_UsesTheFullFee()
    {
        var application = await CreateAndSubmitAsync();

        var response = await _owner.PostAsync(PayUrl(application.Id), null);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var stored = await _factory.FindApplicationAsync(application.Id);
        Assert.Equal(ApplicationStatus.Paid, stored!.Status);
    }

    [Fact]
    public async Task Pay_Twice_SecondCallIsAlreadyProcessed()
    {
        var application = await CreateAndSubmitAsync();
        await _owner.PostAsync(PayUrl(application.Id), null);
        var historyBefore = await _factory.CountHistoryAsync(application.Id);

        var response = await _owner.PostAsync(PayUrl(application.Id), null);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = (await response.Content.ReadFromJsonAsync<BankWebhookResponse>())!;
        Assert.Equal(BankWebhookResponse.AlreadyProcessed, body.Result);
        Assert.Equal(historyBefore, await _factory.CountHistoryAsync(application.Id));
    }

    [Fact]
    public async Task Pay_WithWrongAmount_ReturnsBadRequestAndKeepsPaymentPending()
    {
        var application = await CreateAndSubmitAsync();

        var response = await _owner.PostAsJsonAsync(
            PayUrl(application.Id), new SimulatedPaymentRequest { Amount = _factory.PaymentSettings.Fee - 1 });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var payment = await _factory.FindPaymentAsync(application.Id);
        Assert.Equal(PaymentStatus.Pending, payment!.Status);
    }

    [Fact]
    public async Task Pay_ApplicationWithoutPayment_ReturnsNotFound()
    {
        var draft = await CreateDraftAsync();

        var response = await _owner.PostAsync(PayUrl(draft.Id), null);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Pay_WithoutToken_ReturnsUnauthorized()
    {
        var application = await CreateAndSubmitAsync();

        var response = await _factory.CreateClient().PostAsync(PayUrl(application.Id), null);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Pay_OutsideDevelopment_ReturnsNotFound()
    {
        var application = await CreateAndSubmitAsync();

        // Môi trường Production không đọc appsettings.Development.json nên phải chép các mục cần thiết sang.
        var configuration = _factory.Services.GetRequiredService<IConfiguration>();
        var settings = new Dictionary<string, string?>();
        foreach (var section in new[] { "Jwt", "Payment", "Bank", "Signing" })
        {
            foreach (var pair in configuration.GetSection(section).AsEnumerable(makePathsRelative: false))
            {
                if (pair.Value is not null)
                {
                    settings[pair.Key] = pair.Value;
                }
            }
        }

        await using var production = _factory.WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Production");

            // Program.cs đọc cấu hình ngay khi khởi động, nên phải đưa vào bằng UseSetting.
            foreach (var (key, value) in settings)
            {
                builder.UseSetting(key, value);
            }
        });
        var client = production.CreateClient();
        await AuthenticateAsync(client);

        var response = await client.PostAsync(PayUrl(application.Id), null);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        var payment = await _factory.FindPaymentAsync(application.Id);
        Assert.Equal(PaymentStatus.Pending, payment!.Status);
    }

    private static string PayUrl(long applicationId) => $"/api/dev/bank-simulator/{applicationId}/pay";

    private static async Task AuthenticateAsync(HttpClient client)
    {
        var email = $"prod-{Guid.NewGuid():N}@example.com";
        var register = await client.PostAsJsonAsync("/api/auth/register",
            new RegisterRequest { Email = email, Password = "MatKhau123", FullName = "Người dùng thử" });
        register.EnsureSuccessStatusCode();

        var login = await client.PostAsJsonAsync("/api/auth/login",
            new LoginRequest { Email = email, Password = "MatKhau123" });
        login.EnsureSuccessStatusCode();
        var token = (await login.Content.ReadFromJsonAsync<TokenResponse>())!;
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token.AccessToken);
    }

    private async Task<ApplicationResponse> CreateDraftAsync()
    {
        var request = new ApplicationRequest
        {
            TrademarkName = "Gia lap ngan hang",
            Description = "Mô tả thử",
            NiceClasses = "9,35",
            ApplicantName = "Nguyễn Văn A",
            ApplicantAddress = "Hà Nội"
        };
        var created = await _owner.PostAsJsonAsync(ApplicationsUrl, request);
        created.EnsureSuccessStatusCode();
        return (await created.Content.ReadFromJsonAsync<ApplicationResponse>())!;
    }

    private async Task<ApplicationResponse> CreateAndSubmitAsync()
    {
        var draft = await CreateDraftAsync();
        var submitted = await _owner.PostAsync($"{ApplicationsUrl}/{draft.Id}/submit", null);
        submitted.EnsureSuccessStatusCode();
        return (await submitted.Content.ReadFromJsonAsync<ApplicationResponse>())!;
    }
}
