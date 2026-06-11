using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Vortex.DTOs.Request.Platform;
using Vortex.DTOs.Response;
using Vortex.DTOs.Response.Platform;
using Vortex.Interfaces;

namespace Vortex.Controllers.V1;

[ApiController]
[Route(ApiRoutes.V1 + "/platform")]
public class PlatformController : ControllerBase
{
    private readonly IPlatformService _service;

    public PlatformController(IPlatformService service) => _service = service;

    private bool IsSuperAdmin =>
        User.Claims.Any(c => c.Type == "role" && c.Value == "SuperAdmin");

    [HttpPost("login")]
    [AllowAnonymous]
    public async Task<IActionResult> Login([FromBody] PlatformLoginRequest request)
    {
        var result = await _service.LoginAsync(request);
        return Ok(ApiResponse<PlatformLoginResponse>.Ok(result));
    }

    [HttpGet("tenants")]
    [Authorize]
    public async Task<IActionResult> GetTenants()
    {
        if (!IsSuperAdmin) return Forbid();
        var result = await _service.GetTenantsAsync();
        return Ok(ApiResponse<List<TenantListResponse>>.Ok(result));
    }

    [HttpPost("tenants")]
    [Authorize]
    public async Task<IActionResult> CreateTenant([FromBody] CreateTenantRequest request)
    {
        if (!IsSuperAdmin) return Forbid();
        var result = await _service.CreateTenantAsync(request);
        return Ok(ApiResponse<CreateTenantResponse>.Ok(result));
    }

    [HttpPut("tenants/{id:guid}/activate")]
    [Authorize]
    public async Task<IActionResult> ActivateTenant(Guid id)
    {
        if (!IsSuperAdmin) return Forbid();
        var result = await _service.ToggleTenantAsync(id, true);
        return Ok(ApiResponse<TenantListResponse>.Ok(result));
    }

    [HttpPut("tenants/{id:guid}/deactivate")]
    [Authorize]
    public async Task<IActionResult> DeactivateTenant(Guid id)
    {
        if (!IsSuperAdmin) return Forbid();
        var result = await _service.ToggleTenantAsync(id, false);
        return Ok(ApiResponse<TenantListResponse>.Ok(result));
    }
}
