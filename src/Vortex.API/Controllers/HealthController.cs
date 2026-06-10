using Microsoft.AspNetCore.Mvc;
using Vortex.Application.DTOs.Response;

namespace Vortex.API.Controllers;

[ApiController]
[Route(ApiRoutes.V1 + "/[controller]")]
public class HealthController : ControllerBase
{
    [HttpGet]
    public IActionResult Get() =>
        Ok(ApiResponse<object>.Ok(
            new { Timestamp = DateTime.UtcNow },
            "Vortex API is running"));
}
