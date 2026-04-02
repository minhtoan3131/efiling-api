using EFiling.Api.Dtos;
using EFiling.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace EFiling.Api.Controllers;

[ApiController]
[Route("api/auth")]
public class AuthController : ControllerBase
{
    private readonly AuthService _service;

    public AuthController(AuthService service)
    {
        _service = service;
    }

    /// <summary>Đăng ký tài khoản công dân mới.</summary>
    [HttpPost("register")]
    [ProducesResponseType<UserResponse>(StatusCodes.Status201Created)]
    public async Task<ActionResult<UserResponse>> Register(RegisterRequest request)
    {
        var user = await _service.RegisterAsync(request);
        return StatusCode(StatusCodes.Status201Created, user);
    }
    
    [HttpPost("login")]
    public async Task<ActionResult<TokenResponse>> Login(LoginRequest request)
    {
        return await _service.LoginAsync(request);
    }
}