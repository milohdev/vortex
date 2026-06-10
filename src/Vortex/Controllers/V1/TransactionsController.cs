using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Vortex.DTOs.Request;
using Vortex.DTOs.Response;
using Vortex.Interfaces;

namespace Vortex.Controllers.V1;

[ApiController]
[Route(ApiRoutes.V1 + "/transactions")]
[Authorize]
public class TransactionsController : ControllerBase
{
    private readonly ITransactionService _service;

    public TransactionsController(ITransactionService service) => _service = service;

    private Guid CurrentUserId =>
        Guid.Parse(User.FindFirst("user_id")!.Value);

    private Guid ParseIdempotencyKey(out IActionResult? error)
    {
        var raw = Request.Headers["Idempotency-Key"].FirstOrDefault() ?? "";
        if (Guid.TryParse(raw, out var key)) { error = null; return key; }
        error = BadRequest(ApiResponse<object>.Fail(
            "INVALID_IDEMPOTENCY_KEY", "Idempotency-Key header must be a valid UUID."));
        return Guid.Empty;
    }

    private Guid CorrelationId => Guid.TryParse(
        HttpContext.Items["CorrelationId"]?.ToString(), out var cid)
        ? cid : Guid.NewGuid();

    [HttpPost("deposit")]
    public async Task<IActionResult> Deposit([FromBody] DepositRequest request)
    {
        var key = ParseIdempotencyKey(out var err);
        if (err is not null) return err;

        var result = await _service.DepositAsync(CurrentUserId, request, key, CorrelationId);
        return Ok(ApiResponse<TransactionResponse>.Ok(result));
    }

    [HttpPost("withdraw")]
    public async Task<IActionResult> Withdraw([FromBody] WithdrawRequest request)
    {
        var key = ParseIdempotencyKey(out var err);
        if (err is not null) return err;

        var result = await _service.WithdrawAsync(CurrentUserId, request, key, CorrelationId);
        return Ok(ApiResponse<TransactionResponse>.Ok(result));
    }

    [HttpGet]
    public async Task<IActionResult> GetTransactions([FromQuery] GetTransactionsRequest request)
    {
        var userIdClaim = User.FindFirst("user_id")?.Value;
        if (!Guid.TryParse(userIdClaim, out var userId))
            return Unauthorized(ApiResponse<object>.Fail("UNAUTHORIZED", "Invalid user token."));

        var role = User.FindFirst("role")?.Value ?? "Cliente";

        var result = await _service.GetTransactionsAsync(request, userId, role);
        return Ok(ApiResponse<PagedTransactionsResponse>.Ok(result));
    }
}