using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Vortex.DTOs.Request;
using Vortex.DTOs.Response;
using Vortex.Interfaces;

namespace Vortex.Controllers.V1;

[ApiController]
[Route(ApiRoutes.V1 + "/correspondent")]
[Authorize]
public class CorrespondentController : ControllerBase
{
    private readonly ICorrespondentService _service;

    public CorrespondentController(ICorrespondentService service)
    {
        _service = service;
    }

    /// <summary>Cliente genera su código PIN de corresponsal.</summary>
    [HttpPost("generate")]
    [Authorize(Roles = "Cliente")]
    public async Task<IActionResult> GenerateCode([FromBody] GenerateCodeRequest request)
    {
        var userId = Guid.Parse(User.FindFirst("user_id")!.Value);
        var result = await _service.GenerateCodeAsync(userId, request);
        return Ok(ApiResponse<CorrespondentCodeResponse>.Ok(result));
    }

    /// <summary>Cajero consulta detalles del PIN sin ejecutar la transacción.</summary>
    [HttpGet("code/{pin}")]
    [Authorize(Roles = "Cajero")]
    public async Task<IActionResult> GetCodeDetails(string pin)
    {
        var result = await _service.GetCodeDetailsAsync(pin);
        return Ok(ApiResponse<CodeDetailsResponse>.Ok(result));
    }

    /// <summary>Cajero confirma y ejecuta la transacción del PIN.</summary>
    [HttpPost("process")]
    [Authorize(Roles = "Cajero")]
    public async Task<IActionResult> ProcessCode([FromBody] ProcessCodeRequest request)
    {
        var cajeroId = Guid.Parse(User.FindFirst("user_id")!.Value);
        var result   = await _service.ProcessCodeAsync(cajeroId, request);
        return Ok(ApiResponse<TransactionResponse>.Ok(result));
    }
}
