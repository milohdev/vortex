using AutoMapper;
using Microsoft.EntityFrameworkCore;
using Vortex.Data;
using Vortex.DTOs.Request;
using Vortex.DTOs.Response;
using Vortex.Enums;
using Vortex.Exceptions;
using Vortex.Interfaces;
using Vortex.Models;

namespace Vortex.Services;

public class TenantService : ITenantService
{
    private readonly VortexDbContext _centralDb;
    private readonly ITenantContext  _tenantContext;
    private readonly IMapper         _mapper;

    public TenantService(VortexDbContext centralDb, ITenantContext tenantContext, IMapper mapper)
    {
        _centralDb     = centralDb;
        _tenantContext = tenantContext;
        _mapper        = mapper;
    }

    public async Task<TenantConfigResponse> UpdateConfigAsync(Guid tenantId, UpdateTenantConfigRequest request)
    {
        if (tenantId != _tenantContext.TenantId)
            throw new DomainException("You can only modify your own tenant configuration.");

        var tenant = await _centralDb.Tenants
            .FirstOrDefaultAsync(t => t.Id == tenantId)
            ?? throw new NotFoundException("Tenant", tenantId);

        if (request.CommissionType != null)
        {
            if (!Enum.TryParse<CommissionType>(request.CommissionType, ignoreCase: true, out var ct))
                throw new DomainException($"Invalid commission type '{request.CommissionType}'. Must be 'Fixed' or 'Percentage'.");
            tenant.CommissionType = ct;
        }

        if (request.CommissionValue.HasValue)
            tenant.CommissionValue = request.CommissionValue.Value;

        if (request.MaxTransactionLimit.HasValue)
            tenant.MaxTransactionLimit = request.MaxTransactionLimit.Value;

        if (request.ExchangeRates != null)
            tenant.ExchangeRates = request.ExchangeRates
                .Select(r => new ExchangeRate { From = r.From, To = r.To, Rate = r.Rate })
                .ToList();

        if (request.WebhookUrl != null)
            tenant.WebhookUrl = request.WebhookUrl == "" ? null : request.WebhookUrl;

        tenant.UpdatedAt = DateTime.UtcNow;

        await _centralDb.SaveChangesAsync();

        return _mapper.Map<TenantConfigResponse>(tenant);
    }

    public async Task<PublicTenantConfigResponse> GetPublicConfigAsync()
    {
        var tenant = await _centralDb.Tenants
            .AsNoTracking()
            .FirstOrDefaultAsync(t => t.Id == _tenantContext.TenantId)
            ?? throw new NotFoundException("Tenant", _tenantContext.TenantId);

        return new PublicTenantConfigResponse
        {
            CommissionType      = tenant.CommissionType.ToString(),
            CommissionValue     = tenant.CommissionValue,
            MaxTransactionLimit = tenant.MaxTransactionLimit,
            MainCurrency        = tenant.MainCurrency.ToString(),
            ExchangeRates       = tenant.ExchangeRates
                .Select(r => new PublicExchangeRate { From = r.From, To = r.To, Rate = r.Rate })
                .ToList(),
        };
    }

    public async Task<List<PublicTenantResponse>> GetPublicTenantsAsync()
    {
        return await _centralDb.Tenants
            .AsNoTracking()
            .Where(t => t.IsActive)
            .OrderBy(t => t.Name)
            .Select(t => new PublicTenantResponse { Name = t.Name, Slug = t.Slug })
            .ToListAsync();
    }

    public Task<Tenant>            CreateTenantAsync(CreateTenantRequest request)               => throw new NotImplementedException();
    public Task<TenantConfigResponse> GetConfigAsync()                                           => throw new NotImplementedException();
    public Task UpdateExchangeRatesAsync(IEnumerable<ExchangeRateRequest> rates)                => throw new NotImplementedException();
    public Task UpdateWebhookAsync(WebhookConfigRequest request)                                => throw new NotImplementedException();
}
