using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Vortex.DTOs.Request;
using Vortex.DTOs.Response;
using Vortex.Interfaces;

namespace Vortex.Controllers.V1;

[ApiController]
[Route(ApiRoutes.V1 + "/audit-logs")]
[Authorize]
public class AuditLogsController : ControllerBase
{
    private readonly IAuditLogQueryService _service;

    public AuditLogsController(IAuditLogQueryService service) => _service = service;

    private bool IsAdmin => User.Claims.Any(c => c.Type == "role" && c.Value == "Administrador");

    [HttpGet]
    public async Task<IActionResult> GetAuditLogs([FromQuery] GetAuditLogsRequest request)
    {
        if (!IsAdmin) return Forbid();

        var tenantIdClaim = User.FindFirst("tenant_id")?.Value;
        if (!Guid.TryParse(tenantIdClaim, out var tenantId))
            return Unauthorized(ApiResponse<object>.Fail("UNAUTHORIZED", "Invalid tenant token."));

        var result = await _service.GetAuditLogsAsync(request, tenantId);
        return Ok(ApiResponse<PagedAuditLogsResponse>.Ok(result));
    }
}
