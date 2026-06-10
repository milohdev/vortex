using AutoMapper;
using Microsoft.EntityFrameworkCore;
using Vortex.Data;
using Vortex.DTOs.Request;
using Vortex.DTOs.Response;
using Vortex.Interfaces;

namespace Vortex.Services;

public class TransactionService : ITransactionService
{
    private readonly TenantDbContext _db;
    private readonly ITenantContext  _tenantContext;
    private readonly VortexDbContext _centralDb;
    private readonly IMapper         _mapper;

    public TransactionService(TenantDbContext db, ITenantContext tenantContext, VortexDbContext centralDb, IMapper mapper)
    {
        _db            = db;
        _tenantContext = tenantContext;
        _centralDb     = centralDb;
        _mapper        = mapper;
    }

    public Task<TransactionResponse> DepositAsync(Guid userId, DepositRequest request, Guid idempotencyKey, Guid correlationId)   => throw new NotImplementedException();
    public Task<TransactionResponse> WithdrawAsync(Guid userId, WithdrawRequest request, Guid idempotencyKey, Guid correlationId) => throw new NotImplementedException();
    public Task<TransactionResponse> TransferAsync(Guid userId, TransferRequest request, Guid idempotencyKey, Guid correlationId) => throw new NotImplementedException();

    public async Task<PagedTransactionsResponse> GetTransactionsAsync(GetTransactionsRequest request, Guid userId, string role)
    {
        var query = _db.Transactions.AsNoTracking().AsQueryable();

        if (role == "client")
        {
            var userAccountIds = await _db.Accounts
                .AsNoTracking()
                .Where(a => a.UserId == userId)
                .Select(a => a.Id)
                .ToListAsync();

            query = query.Where(t =>
                (t.SourceAccountId.HasValue && userAccountIds.Contains(t.SourceAccountId.Value)) ||
                (t.DestAccountId.HasValue   && userAccountIds.Contains(t.DestAccountId.Value)));
        }

        if (request.Type.HasValue)
            query = query.Where(t => t.Type == request.Type.Value);

        if (request.DateFrom.HasValue)
            query = query.Where(t => t.CreatedAt >= request.DateFrom.Value);

        if (request.DateTo.HasValue)
            query = query.Where(t => t.CreatedAt <= request.DateTo.Value);

        var total = await query.CountAsync();

        var pageSize = Math.Min(request.PageSize, 100);
        var items = await query
            .OrderByDescending(t => t.CreatedAt)
            .Skip((request.Page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        return new PagedTransactionsResponse
        {
            Data       = _mapper.Map<List<TransactionResponse>>(items),
            Page       = request.Page,
            PageSize   = pageSize,
            Total      = total,
            TotalPages = (int)Math.Ceiling((double)total / pageSize)
        };
    }
}
