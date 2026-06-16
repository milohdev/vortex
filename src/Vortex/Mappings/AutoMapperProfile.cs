using AutoMapper;
using Vortex.DTOs.Request;
using Vortex.DTOs.Response;
using Vortex.DTOs.Response.Platform;
using Vortex.Models;

namespace Vortex.Mappings;

public class AutoMapperProfile : Profile
{
    public AutoMapperProfile()
    {
        // ── Auth (B1) ─────────────────────────────────────────────────────────
        CreateMap<RegisterRequest, User>()
            .ForMember(dest => dest.PasswordHash, opt => opt.Ignore());

        CreateMap<User, RegisterResponse>()
            .ForMember(dest => dest.Role, opt => opt.MapFrom(src => src.Role.ToString()));

        CreateMap<User, LoginUserInfo>()
            .ForMember(dest => dest.Role, opt => opt.MapFrom(src => src.Role.ToString()));

        // ── Accounts (B2) ─────────────────────────────────────────────────────
        CreateMap<Account, AccountResponse>()
            .ForMember(d => d.Status,     o => o.MapFrom(s => s.Status.ToString().ToLower()))
            .ForMember(d => d.HolderName, o => o.MapFrom(s =>
                s.User != null ? $"{s.User.FirstName} {s.User.LastName}".Trim() : (string?)null));

        // ── Transactions (B2) ─────────────────────────────────────────────────
        CreateMap<Transaction, TransactionResponse>()
            .ForMember(d => d.Type,   o => o.MapFrom(s => s.Type.ToString().ToLower()))
            .ForMember(d => d.Status, o => o.MapFrom(s => s.Status.ToString().ToLower()))
            // Null out exchange fields when there was no currency conversion
            .ForMember(d => d.ExchangeRate,    o => o.MapFrom(s =>
                s.OriginalCurrency == s.DestCurrency ? (decimal?)null : s.ExchangeRate))
            .ForMember(d => d.ConvertedAmount, o => o.MapFrom(s =>
                s.OriginalCurrency == s.DestCurrency ? (decimal?)null : s.ConvertedAmount));

        // ── Audit logs ────────────────────────────────────────────────────────
        CreateMap<AuditLog, AuditLogResponse>();

        // ── Tenant config (B1 / TenantService) ────────────────────────────────
        CreateMap<ExchangeRate, ExchangeRateResponse>();

        CreateMap<Tenant, TenantConfigResponse>()
            .ForMember(d => d.CommissionType, o => o.MapFrom(s => s.CommissionType.ToString()))
            .ForMember(d => d.ExchangeRates,  o => o.MapFrom(s => s.ExchangeRates));

        // ── Platform (Super Admin) ─────────────────────────────────────────────
        CreateMap<Tenant, TenantListResponse>()
            .ForMember(d => d.MainCurrency, o => o.MapFrom(s => s.MainCurrency.ToString()));

        CreateMap<PlatformAdmin, PlatformAdminInfo>();
    }
}
