using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Vortex.DTOs.Request;
using Vortex.DTOs.Response;
using Vortex.Interfaces;

namespace Vortex.Controllers.V1;

[ApiController]
[Route(ApiRoutes.V1 + "/auth")]
public class AuthController : ControllerBase
{
    private readonly IAuthService _authService;

    public AuthController(IAuthService authService) => _authService = authService;

    private bool IsAdmin => User.Claims.Any(c => c.Type == "role" && c.Value == "Administrador");

    [HttpPost("login")]
    [AllowAnonymous]
    public async Task<IActionResult> Login([FromBody] LoginRequest request)
    {
        var result = await _authService.LoginAsync(request);
        return Ok(ApiResponse<LoginResponse>.Ok(result));
    }

    [HttpPost("register")]
    [Authorize]
    public async Task<IActionResult> Register([FromBody] RegisterRequest request)
    {
        if (!IsAdmin) return Forbid();
        var result = await _authService.RegisterAsync(request);
        return Ok(ApiResponse<RegisterResponse>.Ok(result));
    }

    [HttpGet("debug")]
    [Authorize]
    public IActionResult Debug()
    {
        var claims = User.Claims.Select(c => new { c.Type, c.Value }).ToList();
        return Ok(new { claims });
    }
}
