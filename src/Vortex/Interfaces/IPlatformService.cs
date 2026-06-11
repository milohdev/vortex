using Vortex.DTOs.Request.Platform;
using Vortex.DTOs.Response.Platform;

namespace Vortex.Interfaces;

public interface IPlatformService
{
    Task<PlatformLoginResponse>  LoginAsync(PlatformLoginRequest request);
    Task<List<TenantListResponse>> GetTenantsAsync();
    Task<CreateTenantResponse>   CreateTenantAsync(CreateTenantRequest request);
    Task<TenantListResponse>     ToggleTenantAsync(Guid tenantId, bool isActive);
}
