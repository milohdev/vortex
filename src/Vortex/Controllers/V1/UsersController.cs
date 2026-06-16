using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Vortex.Data;
using Vortex.DTOs.Response;

namespace Vortex.Controllers.V1;

[ApiController]
[Route(ApiRoutes.V1 + "/users")]
[Authorize(Roles = "Administrador")]
public class UsersController : ControllerBase
{
    private readonly TenantDbContext _db;

    public UsersController(TenantDbContext db) => _db = db;

    [HttpGet]
    public async Task<IActionResult> GetUsers()
    {
        var users = await _db.Users
            .AsNoTracking()
            .OrderBy(u => u.FirstName)
            .ThenBy(u => u.LastName)
            .Select(u => new UserListResponse
            {
                Id             = u.Id,
                Email          = u.Email,
                FirstName      = u.FirstName,
                LastName       = u.LastName,
                DocumentNumber = u.DocumentNumber,
                Role           = u.Role.ToString(),
                IsActive       = u.IsActive
            })
            .ToListAsync();

        return Ok(ApiResponse<IEnumerable<UserListResponse>>.Ok(users));
    }
}
