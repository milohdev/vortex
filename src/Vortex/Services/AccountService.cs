using AutoMapper;
using Vortex.Data;
using Vortex.DTOs.Request;
using Vortex.DTOs.Response;
using Vortex.Interfaces;

namespace Vortex.Services;

public class AccountService : IAccountService
{
    private readonly TenantDbContext _db;
    private readonly ITenantContext  _tenantContext;
    private readonly IMapper         _mapper;

    public AccountService(TenantDbContext db, ITenantContext tenantContext, IMapper mapper)
    {
        _db            = db;
        _tenantContext = tenantContext;
        _mapper        = mapper;
    }

    public Task<AccountResponse>              CreateAccountAsync(Guid userId, CreateAccountRequest request) => throw new NotImplementedException();
    public Task<AccountResponse>              GetAccountAsync(Guid accountId, Guid userId)                  => throw new NotImplementedException();
    public Task<IEnumerable<AccountResponse>> GetUserAccountsAsync(Guid userId)                             => throw new NotImplementedException();
}
