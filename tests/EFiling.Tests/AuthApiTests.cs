using System.Net;
using System.Net.Http.Json;
using EFiling.Api.Dtos;
using EFiling.Api.Entities;
using Microsoft.AspNetCore.Mvc;
using Microsoft.IdentityModel.JsonWebTokens;

namespace EFiling.Tests;

[Collection(ApiCollection.Name)]
public class AuthApiTests
{
    private const string RegisterUrl = "/api/auth/register";
    private const string LoginUrl = "/api/auth/login";
    private const string Password = "MatKhau123";

    private readonly ApiFactory _factory;
    private readonly HttpClient _client;

    public AuthApiTests(ApiFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task Register_ValidRequest_ReturnsCreatedCitizenWithNormalizedEmail()
    {
        var email = NewEmail();

        var response = await _client.PostAsJsonAsync(RegisterUrl, NewRegisterRequest($"  {email.ToUpperInvariant()} "));

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var user = await response.Content.ReadFromJsonAsync<UserResponse>();
        Assert.NotNull(user);
        Assert.True(user.Id > 0);
        Assert.Equal(email, user.Email);
        Assert.Equal(UserRole.Citizen, user.Role);
    }

    [Fact]
    public async Task Register_StoresHashedPasswordNotPlainText()
    {
        var email = NewEmail();
        await _client.PostAsJsonAsync(RegisterUrl, NewRegisterRequest(email));

        var stored = await _factory.FindUserAsync(email);

        Assert.NotNull(stored);
        Assert.NotEqual(Password, stored.PasswordHash);
        Assert.DoesNotContain(Password, stored.PasswordHash);
    }

    [Fact]
    public async Task Register_DuplicateEmailIgnoringCase_ReturnsConflict()
    {
        var email = NewEmail();
        await _client.PostAsJsonAsync(RegisterUrl, NewRegisterRequest(email));

        var response = await _client.PostAsJsonAsync(RegisterUrl, NewRegisterRequest(email.ToUpperInvariant()));

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task Register_InvalidRequest_ReturnsBadRequestWithFieldErrors()
    {
        var request = new RegisterRequest { Email = "khong-phai-email", Password = "123", FullName = "" };

        var response = await _client.PostAsJsonAsync(RegisterUrl, request);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<ValidationProblemDetails>();
        Assert.NotNull(problem);
        Assert.Contains("Email", problem.Errors.Keys);
        Assert.Contains("Password", problem.Errors.Keys);
        Assert.Contains("FullName", problem.Errors.Keys);
    }

    [Fact]
    public async Task Login_CorrectCredentials_ReturnsTokenWithUserClaims()
    {
        var email = NewEmail();
        var registered = await RegisterAsync(email);

        var response = await _client.PostAsJsonAsync(LoginUrl, new LoginRequest { Email = email, Password = Password });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var token = await response.Content.ReadFromJsonAsync<TokenResponse>();
        Assert.NotNull(token);
        Assert.Equal("Bearer", token.TokenType);
        Assert.True(token.ExpiresAt > DateTime.UtcNow);

        var jwt = new JsonWebTokenHandler().ReadJsonWebToken(token.AccessToken);
        Assert.Equal(registered.Id.ToString(), jwt.GetClaim("sub").Value);
        Assert.Equal(email, jwt.GetClaim("email").Value);
        Assert.Equal("Citizen", jwt.GetClaim("role").Value);
    }

    [Fact]
    public async Task Login_WrongPasswordOrUnknownEmail_ReturnsUnauthorizedWithSameMessage()
    {
        var email = NewEmail();
        await RegisterAsync(email);

        var wrongPassword = await _client.PostAsJsonAsync(LoginUrl, new LoginRequest { Email = email, Password = "SaiMatKhau" });
        var unknownEmail = await _client.PostAsJsonAsync(LoginUrl, new LoginRequest { Email = NewEmail(), Password = Password });

        Assert.Equal(HttpStatusCode.Unauthorized, wrongPassword.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, unknownEmail.StatusCode);
        var problem1 = await wrongPassword.Content.ReadFromJsonAsync<ProblemDetails>();
        var problem2 = await unknownEmail.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.NotNull(problem1);
        Assert.NotNull(problem2);
        Assert.Equal(problem1.Detail, problem2.Detail);
    }

    // Mỗi bài kiểm thử dùng email riêng nên không cần dọn bảng Users giữa các bài.
    private static string NewEmail() => $"user-{Guid.NewGuid():N}@example.com";

    private static RegisterRequest NewRegisterRequest(string email) => new()
    {
        Email = email,
        Password = Password,
        FullName = "Nguyễn Văn A"
    };

    private async Task<UserResponse> RegisterAsync(string email)
    {
        var response = await _client.PostAsJsonAsync(RegisterUrl, NewRegisterRequest(email));
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<UserResponse>())!;
    }
}
