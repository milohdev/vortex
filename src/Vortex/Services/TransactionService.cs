using AutoMapper;
using Vortex.Data;
using Vortex.DTOs.Request;
using Vortex.DTOs.Response;
using Vortex.Interfaces;

namespace Vortex.Services;

public class TransactionService : ITransactionService
{
    private readonly TenantDbContext  _db;
    private readonly ITenantContext   _tenantContext;
    private readonly VortexDbContext  _centralDb;
    private readonly IMapper          _mapper;

    public TransactionService(TenantDbContext db, ITenantContext tenantContext, VortexDbContext centralDb, IMapper mapper)
    {
        _db            = db;
        _tenantContext = tenantContext;
        _centralDb     = centralDb;
        _mapper        = mapper;
    }

    public Task<TransactionResponse>               DepositAsync(Guid userId, DepositRequest request, Guid idempotencyKey, Guid correlationId)   => throw new NotImplementedException();
    public Task<TransactionResponse>               WithdrawAsync(Guid userId, WithdrawRequest request, Guid idempotencyKey, Guid correlationId) => throw new NotImplementedException();
    public Task<TransactionResponse>               TransferAsync(Guid userId, TransferRequest request, Guid idempotencyKey, Guid correlationId) => throw new NotImplementedException();
    public Task<PagedResponse<TransactionResponse>> GetTransactionsAsync(Guid accountId, Guid userId, TransactionFilter filter)                  => throw new NotImplementedException();
}
