using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Vortex.DTOs.Request;
using Vortex.DTOs.Response;
using Vortex.Interfaces;

namespace Vortex.Controllers.V1;

[ApiController]
[Route(ApiRoutes.V1 + "/transfers")]
[Authorize]
public class TransfersController : ControllerBase
{
    private readonly ITransactionService _service;

    public TransfersController(ITransactionService service) => _service = service;

    private Guid CurrentUserId =>
        Guid.Parse(User.FindFirst("user_id")!.Value);

    /// <summary>
    /// Executes a transfer between two accounts in the same tenant.
    /// Applies commission and multi-currency conversion when applicable.
    /// </summary>
    [HttpPost]
    public async Task<IActionResult> Transfer([FromBody] TransferRequest request)
    {
        var idempotencyKeyStr = Request.Headers["Idempotency-Key"].FirstOrDefault() ?? "";
        if (!Guid.TryParse(idempotencyKeyStr, out var idempotencyKey))
            return BadRequest(ApiResponse<object>.Fail(
                "INVALID_IDEMPOTENCY_KEY", "Idempotency-Key header must be a valid UUID."));

        var correlationId = Guid.TryParse(
            HttpContext.Items["CorrelationId"]?.ToString(), out var cid)
            ? cid : Guid.NewGuid();

        var result = await _service.TransferAsync(CurrentUserId, request, idempotencyKey, correlationId);
        return Ok(ApiResponse<TransactionResponse>.Ok(result));
    }
}
