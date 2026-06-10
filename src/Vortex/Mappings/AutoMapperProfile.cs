using AutoMapper;
using Vortex.DTOs.Response;
using Vortex.Models;

namespace Vortex.Mappings;

public class AutoMapperProfile : Profile
{
    public AutoMapperProfile()
    {
        CreateMap<Account, AccountResponse>()
            .ForMember(d => d.Status, o => o.MapFrom(s => s.Status.ToString().ToLower()));

        CreateMap<Transaction, TransactionResponse>()
            .ForMember(d => d.Type,   o => o.MapFrom(s => s.Type.ToString().ToLower()))
            .ForMember(d => d.Status, o => o.MapFrom(s => s.Status.ToString().ToLower()));

        CreateMap<ExchangeRate, ExchangeRateResponse>();

        CreateMap<Tenant, TenantConfigResponse>()
            .ForMember(d => d.CommissionType,  o => o.MapFrom(s => s.CommissionType.ToString()))
            .ForMember(d => d.ExchangeRates,   o => o.MapFrom(s => s.ExchangeRates));
    }
}
