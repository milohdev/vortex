using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Vortex.DTOs.Request;
using Vortex.DTOs.Response;
using Vortex.Interfaces;

namespace Vortex.Controllers.V1;

[ApiController]
[Route(ApiRoutes.V1 + "/tenants")]
[Authorize]
public class TenantsController : ControllerBase
{
    private readonly ITenantService _service;

    public TenantsController(ITenantService service) => _service = service;

    [HttpPut("{id:guid}")]
    [Authorize(Roles = "Administrador")]
    public async Task<IActionResult> UpdateConfig(Guid id, [FromBody] UpdateTenantConfigRequest request)
    {
        var result = await _service.UpdateConfigAsync(id, request);
        return Ok(ApiResponse<TenantConfigResponse>.Ok(result));
    }
}
