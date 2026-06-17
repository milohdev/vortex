using Vortex.DTOs.Request;
using Vortex.DTOs.Response;
using Vortex.Models;

namespace Vortex.Interfaces;

public interface ITenantService
{
    Task<List<PublicTenantResponse>> GetPublicTenantsAsync();
    Task<Tenant>            CreateTenantAsync(CreateTenantRequest request);
    Task<TenantConfigResponse> GetConfigAsync();
    Task<PublicTenantConfigResponse> GetPublicConfigAsync();
    Task<TenantConfigResponse> UpdateConfigAsync(Guid tenantId, UpdateTenantConfigRequest request);
    Task UpdateExchangeRatesAsync(IEnumerable<ExchangeRateRequest> rates);
    Task UpdateWebhookAsync(WebhookConfigRequest request);
}
