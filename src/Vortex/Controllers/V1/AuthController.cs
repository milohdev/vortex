using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Vortex.DTOs.Request;
using Vortex.DTOs.Response;
using Vortex.Enums;
using Vortex.Interfaces;

namespace Vortex.Controllers.V1;

[ApiController]
[Route(ApiRoutes.V1 + "/auth")]
public class AuthController : ControllerBase
{
    private readonly IAuthService _authService;

    public AuthController(IAuthService authService) => _authService = authService;

    private bool IsAdmin => User.IsInRole("Administrador");

    [HttpPost("login")]
    [AllowAnonymous]
    public async Task<IActionResult> Login([FromBody] LoginRequest request)
    {
        var result = await _authService.LoginAsync(request);
        return Ok(ApiResponse<LoginResponse>.Ok(result));
    }

    [HttpPost("register")]
    [AllowAnonymous]
    public async Task<IActionResult> Register([FromBody] RegisterRequest request)
    {
        if (User.Identity?.IsAuthenticated == true)
        {
            // Flujo admin: solo administradores pueden crear usuarios con cualquier rol
            if (!IsAdmin) return Forbid();
        }
        else
        {
            // Flujo público: siempre se crea como Cliente, slug obligatorio
            request.Role = UserRole.Cliente;
        }

        var result = await _authService.RegisterAsync(request);
        return Ok(ApiResponse<RegisterResponse>.Ok(result));
    }

    [HttpPost("change-password")]
    [Authorize]
    public async Task<IActionResult> ChangePassword([FromBody] ChangePasswordRequest request)
    {
        var userId = Guid.Parse(User.FindFirst("user_id")!.Value);
        await _authService.ChangePasswordAsync(userId, request);
        return Ok(ApiResponse<string>.Ok("ok"));
    }

}
