using Vortex.Data;
using Vortex.DTOs.Request;
using Vortex.DTOs.Response;
using Vortex.Interfaces;

namespace Vortex.Services;

// Auth requires both DBs: central to look up the tenant, then tenant DB to verify credentials.
public class AuthService : IAuthService
{
    private readonly VortexDbContext    _centralDb;
    private readonly TenantDataSourceCache _cache;

    public AuthService(VortexDbContext centralDb, TenantDataSourceCache cache)
    {
        _centralDb = centralDb;
        _cache     = cache;
    }

    public Task<LoginResponse> LoginAsync(LoginRequest request)           => throw new NotImplementedException();
    public Task<LoginResponse> RegisterAsync(RegisterUserRequest request)  => throw new NotImplementedException();
}
