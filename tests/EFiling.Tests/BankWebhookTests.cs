using System.Net;
using System.Net.Http.Json;
using System.Text;
using EFiling.Api.Dtos;
using EFiling.Api.Entities;
using EFiling.Api.Security;
using EFiling.Api.Services;

namespace EFiling.Tests;

[Collection(ApiCollection.Name)]
public class BankWebhookTests : IAsyncLifetime
{
    private const string ApplicationsUrl = "/api/applications";

    private readonly ApiFactory _factory;
    private HttpClient _owner = null!;
    private HttpClient _bank = null!;

    public BankWebhookTests(ApiFactory factory)
    {
        _factory = factory;
    }

    public async Task InitializeAsync()
    {
        await _factory.ClearApplicationsAsync();
        await _factory.ClearCountersAsync();
        await _factory.ClearAuditLogsAsync();
        _owner = await _factory.CreateAuthenticatedClientAsync();

        // Ngân hàng không có tài khoản người dùng: chỉ có chữ ký.
        _bank = _factory.CreateClient();
    }

    public Task DisposeAsync() => Task.CompletedTask;

    private long Fee => _factory.PaymentSettings.Fee;

    [Fact]
    public async Task Webhook_ValidSignature_MarksApplicationAndPaymentAsPaid()
    {
        var application = await CreateAndSubmitAsync();

        var response = await _bank.SendAsync(
            _factory.CreateWebhookRequest(application.ApplicationNumber!, Fee, "GD-001"));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = (await response.Content.ReadFromJsonAsync<BankWebhookResponse>())!;
        Assert.Equal(BankWebhookResponse.Confirmed, body.Result);

        var stored = await _factory.FindApplicationAsync(application.Id);
        Assert.Equal(ApplicationStatus.Paid, stored!.Status);

        var payment = await _factory.FindPaymentAsync(application.Id);
        Assert.Equal(PaymentStatus.Paid, payment!.Status);
        Assert.Equal("GD-001", payment.BankTransactionId);
        Assert.NotNull(payment.PaidAt);

        var history = await _factory.GetHistoryEntriesAsync(application.Id);
        var last = history[^1];
        Assert.Equal(ApplicationStatus.PendingPayment, last.FromStatus);
        Assert.Equal(ApplicationStatus.Paid, last.ToStatus);
        Assert.Null(last.ActorId);
        Assert.Contains("GD-001", last.Note);

        var log = Assert.Single(await _factory.GetAuditLogsAsync(), l => l.Action == AuditActions.PaymentReceived);
        Assert.Null(log.UserId);
        Assert.Equal(AuditEntityTypes.Payment, log.EntityType);
        Assert.Equal(payment.Id, log.EntityId);
    }

    [Fact]
    public async Task Webhook_MissingSignature_ReturnsUnauthorizedAndChangesNothing()
    {
        var application = await CreateAndSubmitAsync();
        var body = ApiFactory.WebhookBody(application.ApplicationNumber!, Fee, "GD-002");

        var response = await _bank.SendAsync(ApiFactory.BuildWebhookRequest(body, signature: null));

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        await AssertStillPendingAsync(application.Id);
    }

    [Fact]
    public async Task Webhook_SignedWithAnotherSecret_ReturnsUnauthorizedAndChangesNothing()
    {
        var application = await CreateAndSubmitAsync();
        var body = ApiFactory.WebhookBody(application.ApplicationNumber!, Fee, "GD-003");

        var response = await _bank.SendAsync(
            ApiFactory.BuildWebhookRequest(body, WebhookSignature.Compute(body, "bi-mat-cua-ke-gia-mao")));

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        await AssertStillPendingAsync(application.Id);
    }

    [Fact]
    public async Task Webhook_BodyChangedAfterSigning_ReturnsUnauthorizedAndChangesNothing()
    {
        var application = await CreateAndSubmitAsync();
        var signed = ApiFactory.WebhookBody(application.ApplicationNumber!, Fee, "GD-004");
        var signature = WebhookSignature.Compute(signed, _factory.BankSettings.WebhookSecret);
        var tampered = ApiFactory.WebhookBody(application.ApplicationNumber!, Fee, "GD-004-KHAC");

        var response = await _bank.SendAsync(ApiFactory.BuildWebhookRequest(tampered, signature));

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        await AssertStillPendingAsync(application.Id);
    }

    [Fact]
    public async Task Webhook_AmountDiffersFromFee_ReturnsBadRequestAndKeepsPaymentPending()
    {
        var application = await CreateAndSubmitAsync();

        var response = await _bank.SendAsync(
            _factory.CreateWebhookRequest(application.ApplicationNumber!, Fee - 1, "GD-005"));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        await AssertStillPendingAsync(application.Id);
    }

    [Fact]
    public async Task Webhook_UnknownPaymentCode_ReturnsNotFound()
    {
        var response = await _bank.SendAsync(_factory.CreateWebhookRequest("4-1999-00001", Fee, "GD-006"));

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Theory]
    [InlineData("khong phai json")]
    [InlineData("{}")]
    [InlineData("{\"transactionId\":\"GD-007\",\"paymentCode\":\"4-2026-00001\",\"amount\":0,\"paidAt\":\"2026-04-20T10:00:00Z\"}")]
    public async Task Webhook_ValidSignatureButInvalidContent_ReturnsBadRequest(string content)
    {
        var body = Encoding.UTF8.GetBytes(content);
        var signature = WebhookSignature.Compute(body, _factory.BankSettings.WebhookSecret);

        var response = await _bank.SendAsync(ApiFactory.BuildWebhookRequest(body, signature));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Webhook_SameTransactionTwice_SecondCallChangesNothing()
    {
        var application = await CreateAndSubmitAsync();
        await _bank.SendAsync(_factory.CreateWebhookRequest(application.ApplicationNumber!, Fee, "GD-008"));
        var historyBefore = await _factory.CountHistoryAsync(application.Id);

        var response = await _bank.SendAsync(
            _factory.CreateWebhookRequest(application.ApplicationNumber!, Fee, "GD-008"));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = (await response.Content.ReadFromJsonAsync<BankWebhookResponse>())!;
        Assert.Equal(BankWebhookResponse.AlreadyProcessed, body.Result);
        Assert.Equal(historyBefore, await _factory.CountHistoryAsync(application.Id));
        Assert.Single(await _factory.GetAuditLogsAsync(), l => l.Action == AuditActions.PaymentReceived);
    }

    [Fact]
    public async Task Webhook_AnotherTransactionForPaidPayment_IsIgnored()
    {
        var application = await CreateAndSubmitAsync();
        await _bank.SendAsync(_factory.CreateWebhookRequest(application.ApplicationNumber!, Fee, "GD-009"));

        var response = await _bank.SendAsync(
            _factory.CreateWebhookRequest(application.ApplicationNumber!, Fee, "GD-009-LAN-HAI"));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var payment = await _factory.FindPaymentAsync(application.Id);
        Assert.Equal("GD-009", payment!.BankTransactionId);
    }

    [Fact]
    public async Task Webhook_TransactionIdUsedByAnotherPayment_ReturnsBadRequest()
    {
        var first = await CreateAndSubmitAsync();
        var second = await CreateAndSubmitAsync();
        await _bank.SendAsync(_factory.CreateWebhookRequest(first.ApplicationNumber!, Fee, "GD-010"));

        var response = await _bank.SendAsync(
            _factory.CreateWebhookRequest(second.ApplicationNumber!, Fee, "GD-010"));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        await AssertStillPendingAsync(second.Id);
    }

    [Fact]
    public async Task Webhook_ApplicationAlreadyMovedOn_ReturnsConflictAndLeavesPaymentPending()
    {
        var application = await CreateAndSubmitAsync();
        await _factory.SetStatusAsync(application.Id, ApplicationStatus.Paid);

        var response = await _bank.SendAsync(
            _factory.CreateWebhookRequest(application.ApplicationNumber!, Fee, "GD-011"));

        // Đổi trạng thái đơn thất bại nên việc đánh dấu khoản phí đã trả cũng bị hủy theo.
        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        var payment = await _factory.FindPaymentAsync(application.Id);
        Assert.Equal(PaymentStatus.Pending, payment!.Status);
        Assert.Null(payment.BankTransactionId);
    }

    [Fact]
    public async Task Webhook_SameTransactionSentConcurrently_IsRecordedExactlyOnce()
    {
        const int calls = 20;
        var application = await CreateAndSubmitAsync();

        // Phát đi 20 lần cùng một thông báo, cùng lúc.
        var responses = await Task.WhenAll(Enumerable.Range(0, calls).Select(_ =>
            _bank.SendAsync(_factory.CreateWebhookRequest(application.ApplicationNumber!, Fee, "GD-012"))));

        Assert.All(responses, r => Assert.Equal(HttpStatusCode.OK, r.StatusCode));
        var results = new List<string>();
        foreach (var response in responses)
        {
            results.Add((await response.Content.ReadFromJsonAsync<BankWebhookResponse>())!.Result);
        }

        Assert.Equal(1, results.Count(r => r == BankWebhookResponse.Confirmed));
        Assert.Equal(calls - 1, results.Count(r => r == BankWebhookResponse.AlreadyProcessed));

        var history = await _factory.GetHistoryEntriesAsync(application.Id);
        Assert.Single(history, h => h.ToStatus == ApplicationStatus.Paid);
        Assert.Single(await _factory.GetAuditLogsAsync(), l => l.Action == AuditActions.PaymentReceived);
    }

    private async Task AssertStillPendingAsync(long applicationId)
    {
        var application = await _factory.FindApplicationAsync(applicationId);
        Assert.Equal(ApplicationStatus.PendingPayment, application!.Status);

        var payment = await _factory.FindPaymentAsync(applicationId);
        Assert.Equal(PaymentStatus.Pending, payment!.Status);
        Assert.Null(payment.BankTransactionId);
        Assert.Null(payment.PaidAt);
    }

    private async Task<ApplicationResponse> CreateAndSubmitAsync()
    {
        var request = new ApplicationRequest
        {
            TrademarkName = "Thanh toan",
            Description = "Mô tả thử",
            NiceClasses = "9,35",
            ApplicantName = "Nguyễn Văn A",
            ApplicantAddress = "Hà Nội"
        };
        var created = await _owner.PostAsJsonAsync(ApplicationsUrl, request);
        created.EnsureSuccessStatusCode();
        var application = (await created.Content.ReadFromJsonAsync<ApplicationResponse>())!;

        var submitted = await _owner.PostAsync($"{ApplicationsUrl}/{application.Id}/submit", null);
        submitted.EnsureSuccessStatusCode();
        return (await submitted.Content.ReadFromJsonAsync<ApplicationResponse>())!;
    }
}
