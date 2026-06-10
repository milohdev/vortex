using Microsoft.AspNetCore.Mvc;
using Vortex.DTOs.Response;

namespace Vortex.Controllers.V1;

[ApiController]
[Route("api/v1/[controller]")]
public class HealthController : ControllerBase
{
    [HttpGet]
    public IActionResult Get()
        => Ok(ApiResponse<object>.Ok(new { status = "alive" }, "Vortex API is running"));
}
