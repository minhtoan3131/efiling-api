using System.Net;
using System.Net.Http.Json;
using EFiling.Api.Dtos;
using EFiling.Api.Entities;

namespace EFiling.Tests;

[Collection(ApiCollection.Name)]
public class ApplicationPaymentTests : IAsyncLifetime
{
    private const string BaseUrl = "/api/applications";

    private readonly ApiFactory _factory;
    private HttpClient _owner = null!;
    private HttpClient _other = null!;

    public ApplicationPaymentTests(ApiFactory factory)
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

    [Fact]
    public async Task GetPayment_Owner_ReturnsFeeCodeAndQrContent()
    {
        var submitted = await CreateAndSubmitAsync(_owner);

        var response = await _owner.GetAsync($"{BaseUrl}/{submitted.Id}/payment");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var payment = (await response.Content.ReadFromJsonAsync<PaymentResponse>())!;
        Assert.Equal(_factory.PaymentSettings.Fee, payment.Amount);
        Assert.Equal(submitted.ApplicationNumber, payment.PaymentCode);
        Assert.Equal(PaymentStatus.Pending, payment.Status);
        Assert.Contains(submitted.ApplicationNumber!, payment.QrContent);
        Assert.Null(payment.PaidAt);
    }

    [Fact]
    public async Task GetPayment_DraftApplication_ReturnsNotFound()
    {
        var created = await CreateAsync(_owner);

        var response = await _owner.GetAsync($"{BaseUrl}/{created.Id}/payment");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task GetPayment_ApplicationOfAnotherUser_ReturnsNotFound()
    {
        var submitted = await CreateAndSubmitAsync(_owner);

        var response = await _other.GetAsync($"{BaseUrl}/{submitted.Id}/payment");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task GetPayment_Officer_ReturnsForbidden()
    {
        var submitted = await CreateAndSubmitAsync(_owner);
        var officer = await _factory.CreateAuthenticatedClientAsync(UserRole.Officer);

        var response = await officer.GetAsync($"{BaseUrl}/{submitted.Id}/payment");

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task GetPayment_WithoutToken_ReturnsUnauthorized()
    {
        var submitted = await CreateAndSubmitAsync(_owner);

        var response = await _factory.CreateClient().GetAsync($"{BaseUrl}/{submitted.Id}/payment");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    private static async Task<ApplicationResponse> CreateAsync(HttpClient client)
    {
        var request = new ApplicationRequest
        {
            TrademarkName = "Xem phi",
            Description = "Mô tả thử",
            NiceClasses = "9,35",
            ApplicantName = "Nguyễn Văn A",
            ApplicantAddress = "Hà Nội"
        };
        var response = await client.PostAsJsonAsync(BaseUrl, request);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<ApplicationResponse>())!;
    }

    private static async Task<ApplicationResponse> CreateAndSubmitAsync(HttpClient client)
    {
        var created = await CreateAsync(client);
        var response = await client.PostAsync($"{BaseUrl}/{created.Id}/submit", null);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<ApplicationResponse>())!;
    }
}
