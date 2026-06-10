using Vortex.Data;
using Vortex.DTOs.Request;
using Vortex.DTOs.Response;
using Vortex.Interfaces;
using Vortex.Models;

namespace Vortex.Services;

public class TenantService : ITenantService
{
    private readonly VortexDbContext _db;
    private readonly ITenantContext  _tenantContext;

    public TenantService(VortexDbContext db, ITenantContext tenantContext)
    {
        _db            = db;
        _tenantContext = tenantContext;
    }

    public Task<Tenant>            CreateTenantAsync(CreateTenantRequest request)        => throw new NotImplementedException();
    public Task<TenantConfigResponse> GetConfigAsync()                                   => throw new NotImplementedException();
    public Task<TenantConfigResponse> UpdateConfigAsync(UpdateTenantConfigRequest request) => throw new NotImplementedException();
    public Task UpdateExchangeRatesAsync(IEnumerable<ExchangeRateRequest> rates)         => throw new NotImplementedException();
    public Task UpdateWebhookAsync(WebhookConfigRequest request)                         => throw new NotImplementedException();
}
