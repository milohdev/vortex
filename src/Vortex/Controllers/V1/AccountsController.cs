using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Vortex.DTOs.Request;
using Vortex.DTOs.Response;
using Vortex.Interfaces;

namespace Vortex.Controllers.V1;

[ApiController]
[Route(ApiRoutes.V1 + "/accounts")]
[Authorize]
public class AccountsController : ControllerBase
{
    private readonly IAccountService _service;

    public AccountsController(IAccountService service) => _service = service;

    private Guid CurrentUserId =>
        Guid.Parse(User.FindFirst("user_id")!.Value);

    // Admin only — creates an account for any user in the tenant
    [HttpPost]
    [Authorize(Roles = "Administrador")]
    public async Task<IActionResult> Create([FromBody] CreateAccountRequest request)
    {
        var result = await _service.CreateAccountAsync(request);
        return Ok(ApiResponse<AccountResponse>.Ok(result));
    }

    // Admin → all tenant accounts. Client → only their own.
    [HttpGet]
    public async Task<IActionResult> GetAll()
    {
        var isAdmin = User.IsInRole("Administrador");
        var result = await _service.GetAccountsAsync(CurrentUserId, isAdmin);
        return Ok(ApiResponse<IEnumerable<AccountResponse>>.Ok(result));
    }

    // Admin → any account. Client → only if it belongs to them.
    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetById(Guid id)
    {
        var isAdmin = User.IsInRole("Administrador");
        var result = await _service.GetAccountAsync(id, CurrentUserId, isAdmin);
        return Ok(ApiResponse<AccountResponse>.Ok(result));
    }

    // Admin only — sets status to inactive
    [HttpPut("{id:guid}/deactivate")]
    [Authorize(Roles = "Administrador")]
    public async Task<IActionResult> Deactivate(Guid id)
    {
        var result = await _service.DeactivateAccountAsync(id);
        return Ok(ApiResponse<AccountResponse>.Ok(result));
    }

    // Admin only — reactivates an inactive account
    [HttpPut("{id:guid}/activate")]
    [Authorize(Roles = "Administrador")]
    public async Task<IActionResult> Activate(Guid id)
    {
        var result = await _service.ActivateAccountAsync(id);
        return Ok(ApiResponse<AccountResponse>.Ok(result));
    }

    // Any authenticated user — resolves account number to public info for QR transfer
    [HttpGet("lookup/{accountNumber}")]
    public async Task<IActionResult> LookupByNumber(string accountNumber)
    {
        var result = await _service.GetAccountByNumberAsync(accountNumber);
        return Ok(ApiResponse<AccountLookupResponse>.Ok(result));
    }

    // Admin only — blocks the account permanently (irreversible)
    [HttpDelete("{id:guid}")]
    [Authorize(Roles = "Administrador")]
    public async Task<IActionResult> Delete(Guid id)
    {
        var result = await _service.BlockAccountAsync(id);
        return Ok(ApiResponse<AccountResponse>.Ok(result));
    }
}
