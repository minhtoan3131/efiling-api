using System.Net;
using System.Net.Http.Json;
using EFiling.Api.Dtos;
using EFiling.Api.Entities;
using EFiling.Api.Services;
using Microsoft.IdentityModel.JsonWebTokens;

namespace EFiling.Tests;

[Collection(ApiCollection.Name)]
public class AuditLogApiTests : IAsyncLifetime
{
    private const string ApplicationsUrl = "/api/applications";
    private const string ReviewUrl = "/api/review/applications";

    private readonly ApiFactory _factory;
    private HttpClient _citizen = null!;
    private HttpClient _officer = null!;

    public AuditLogApiTests(ApiFactory factory)
    {
        _factory = factory;
    }

    public async Task InitializeAsync()
    {
        await _factory.ClearApplicationsAsync();
        await _factory.ClearCountersAsync();
        _citizen = await _factory.CreateAuthenticatedClientAsync();
        _officer = await _factory.CreateAuthenticatedClientAsync(UserRole.Officer);

        // Đăng ký và đăng nhập của hai client trên cũng đã sinh nhật ký.
        await _factory.ClearAuditLogsAsync();
    }

    public Task DisposeAsync() => Task.CompletedTask;

    [Fact]
    public async Task Register_WritesAuditLog()
    {
        var email = $"audit-{Guid.NewGuid():N}@example.com";

        var response = await _factory.CreateClient().PostAsJsonAsync("/api/auth/register",
            new RegisterRequest { Email = email, Password = "MatKhau123", FullName = "Nguoi dung" });
        response.EnsureSuccessStatusCode();

        var user = await _factory.FindUserAsync(email);
        var log = Assert.Single(await _factory.GetAuditLogsAsync());
        Assert.Equal(AuditActions.UserRegistered, log.Action);
        Assert.Equal(user!.Id, log.UserId);
        Assert.Equal(user.Id, log.EntityId);
    }

    [Fact]
    public async Task Login_Succeeded_WritesAuditLogWithUserId()
    {
        var email = $"audit-{Guid.NewGuid():N}@example.com";
        var client = _factory.CreateClient();
        await client.PostAsJsonAsync("/api/auth/register",
            new RegisterRequest { Email = email, Password = "MatKhau123", FullName = "Nguoi dung" });
        await _factory.ClearAuditLogsAsync();

        var response = await client.PostAsJsonAsync("/api/auth/login",
            new LoginRequest { Email = email, Password = "MatKhau123" });
        response.EnsureSuccessStatusCode();

        var user = await _factory.FindUserAsync(email);
        var log = Assert.Single(await _factory.GetAuditLogsAsync());
        Assert.Equal(AuditActions.LoginSucceeded, log.Action);
        Assert.Equal(user!.Id, log.UserId);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Login_Failed_WritesAuditLogWithoutUserId(bool emailExists)
    {
        var email = $"audit-{Guid.NewGuid():N}@example.com";
        var client = _factory.CreateClient();
        if (emailExists)
        {
            await client.PostAsJsonAsync("/api/auth/register",
                new RegisterRequest { Email = email, Password = "MatKhau123", FullName = "Nguoi dung" });
            await _factory.ClearAuditLogsAsync();
        }

        var response = await client.PostAsJsonAsync("/api/auth/login",
            new LoginRequest { Email = email, Password = "MatKhauSai999" });

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        var log = Assert.Single(await _factory.GetAuditLogsAsync());
        Assert.Equal(AuditActions.LoginFailed, log.Action);
        Assert.Null(log.UserId);
        Assert.Null(log.Detail);
    }

    [Fact]
    public async Task CreateUpdateDelete_WriteOneLogEach()
    {
        var created = await CreateAsync("Nhat ky");
        var update = await _citizen.PutAsJsonAsync($"{ApplicationsUrl}/{created.Id}", NewRequest("Nhat ky sua"));
        update.EnsureSuccessStatusCode();
        var delete = await _citizen.DeleteAsync($"{ApplicationsUrl}/{created.Id}");
        delete.EnsureSuccessStatusCode();

        var logs = await _factory.GetAuditLogsAsync();
        Assert.Equal(
            [AuditActions.ApplicationCreated, AuditActions.ApplicationUpdated, AuditActions.ApplicationDeleted],
            logs.Select(l => l.Action));
        Assert.All(logs, l =>
        {
            Assert.Equal(UserIdOf(_citizen), l.UserId);
            Assert.Equal(AuditEntityTypes.Application, l.EntityType);
            Assert.Equal(created.Id, l.EntityId);
        });
    }

    [Fact]
    public async Task Submit_WritesLogWithApplicationNumber()
    {
        var created = await CreateAsync("Nop don");
        await _factory.ClearAuditLogsAsync();

        var response = await _citizen.PostAsync($"{ApplicationsUrl}/{created.Id}/submit", null);
        var submitted = (await response.Content.ReadFromJsonAsync<ApplicationResponse>())!;

        var log = Assert.Single(await _factory.GetAuditLogsAsync());
        Assert.Equal(AuditActions.ApplicationSubmitted, log.Action);
        Assert.Equal(created.Id, log.EntityId);
        Assert.Equal(submitted.ApplicationNumber, log.Detail);
    }

    [Fact]
    public async Task Submit_Rejected_WritesNoLog()
    {
        var created = await CreateAsync("Nop hai lan");
        await _citizen.PostAsync($"{ApplicationsUrl}/{created.Id}/submit", null);
        await _factory.ClearAuditLogsAsync();

        var again = await _citizen.PostAsync($"{ApplicationsUrl}/{created.Id}/submit", null);

        Assert.Equal(HttpStatusCode.Conflict, again.StatusCode);
        Assert.Empty(await _factory.GetAuditLogsAsync());
    }

    [Fact]
    public async Task Review_StartApprove_WriteLogsWithOfficerId()
    {
        var id = await CreatePaidApplicationAsync("Tham dinh");
        await _factory.ClearAuditLogsAsync();

        (await _officer.PostAsync($"{ReviewUrl}/{id}/start", null)).EnsureSuccessStatusCode();
        (await _officer.PostAsync($"{ReviewUrl}/{id}/approve", null)).EnsureSuccessStatusCode();

        var logs = await _factory.GetAuditLogsAsync();
        Assert.Equal([AuditActions.ReviewStarted, AuditActions.ApplicationApproved], logs.Select(l => l.Action));
        Assert.All(logs, l =>
        {
            Assert.Equal(UserIdOf(_officer), l.UserId);
            Assert.Equal(id, l.EntityId);
        });
    }

    [Fact]
    public async Task Review_Reject_WritesLogWithoutStoringTheReason()
    {
        var id = await CreatePaidApplicationAsync("Tu choi");
        (await _officer.PostAsync($"{ReviewUrl}/{id}/start", null)).EnsureSuccessStatusCode();
        await _factory.ClearAuditLogsAsync();

        var response = await _officer.PostAsJsonAsync($"{ReviewUrl}/{id}/reject", new RejectRequest { Reason = "Trung nhan hieu" });
        response.EnsureSuccessStatusCode();

        var log = Assert.Single(await _factory.GetAuditLogsAsync());
        Assert.Equal(AuditActions.ApplicationRejected, log.Action);
        Assert.Null(log.Detail);
    }

    [Fact]
    public async Task AuditLogs_NeverContainPasswordsOrTokens()
    {
        var email = $"audit-{Guid.NewGuid():N}@example.com";
        var client = _factory.CreateClient();
        await client.PostAsJsonAsync("/api/auth/register",
            new RegisterRequest { Email = email, Password = "MatKhauBiMat123", FullName = "Nguoi dung" });
        await client.PostAsJsonAsync("/api/auth/login", new LoginRequest { Email = email, Password = "MatKhauBiMat123" });
        await client.PostAsJsonAsync("/api/auth/login", new LoginRequest { Email = email, Password = "SaiMatKhau999" });

        var logs = await _factory.GetAuditLogsAsync();

        Assert.NotEmpty(logs);
        Assert.DoesNotContain(logs, l => l.Detail is not null && (l.Detail.Contains("MatKhau") || l.Detail.Contains("eyJ")));
    }

    private static long UserIdOf(HttpClient client)
    {
        var token = client.DefaultRequestHeaders.Authorization!.Parameter!;
        return long.Parse(new JsonWebTokenHandler().ReadJsonWebToken(token).GetClaim("sub").Value);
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
        var response = await _citizen.PostAsJsonAsync(ApplicationsUrl, NewRequest(trademarkName));
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<ApplicationResponse>())!;
    }

    private async Task<long> CreatePaidApplicationAsync(string trademarkName)
    {
        var created = await CreateAsync(trademarkName);
        (await _citizen.PostAsync($"{ApplicationsUrl}/{created.Id}/submit", null)).EnsureSuccessStatusCode();
        await _factory.SetStatusAsync(created.Id, ApplicationStatus.Paid);
        return created.Id;
    }
}
