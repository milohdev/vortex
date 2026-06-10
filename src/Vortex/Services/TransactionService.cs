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

public class TransactionService : ITransactionService
{
    private readonly TenantDbContext _db;
    private readonly ITenantContext  _tenantContext;
    private readonly VortexDbContext _centralDb;
    private readonly WebhookService  _webhook;
    private readonly IMapper         _mapper;

    public TransactionService(
        TenantDbContext db,
        ITenantContext  tenantContext,
        VortexDbContext centralDb,
        WebhookService  webhook,
        IMapper         mapper)
    {
        _db            = db;
        _tenantContext = tenantContext;
        _centralDb     = centralDb;
        _webhook       = webhook;
        _mapper        = mapper;
    }

    // ─────────────────────────────────────────────────────────────────────────
    // DEPOSIT
    // ─────────────────────────────────────────────────────────────────────────
    public async Task<TransactionResponse> DepositAsync(
        Guid userId, DepositRequest request, Guid idempotencyKey, Guid correlationId)
    {
        var account = await _db.Accounts.FindAsync(request.AccountId)
            ?? throw new NotFoundException("Account", request.AccountId);

        if (account.Status != AccountStatus.Active)
            throw new InactiveAccountException("Account is not active.");

        if (account.UserId != userId)
            throw new UnauthorizedTenantException("Access denied to this account.");

        account.Balance  += request.Amount;
        account.UpdatedAt = DateTime.UtcNow;

        var transaction = BuildTransaction(
            type:             TransactionType.Deposit,
            sourceAccountId:  null,
            destAccountId:    account.Id,
            amount:           request.Amount,
            originalCurrency: account.Currency,
            commission:       0m,
            exchangeRate:     1m,
            convertedAmount:  request.Amount,
            destCurrency:     account.Currency,
            idempotencyKey:   idempotencyKey,
            correlationId:    correlationId);

        _db.Transactions.Add(transaction);
        await _db.SaveChangesAsync();

        return _mapper.Map<TransactionResponse>(transaction);
    }

    // ─────────────────────────────────────────────────────────────────────────
    // WITHDRAWAL
    // ─────────────────────────────────────────────────────────────────────────
    public async Task<TransactionResponse> WithdrawAsync(
        Guid userId, WithdrawRequest request, Guid idempotencyKey, Guid correlationId)
    {
        var account = await _db.Accounts.FindAsync(request.AccountId)
            ?? throw new NotFoundException("Account", request.AccountId);

        if (account.Status != AccountStatus.Active)
            throw new InactiveAccountException("Account is not active.");

        if (account.UserId != userId)
            throw new UnauthorizedTenantException("Access denied to this account.");

        var tenant = await GetTenantConfigAsync();

        if (request.Amount > tenant.MaxTransactionLimit)
            throw new DomainException($"Amount exceeds the maximum transaction limit of {tenant.MaxTransactionLimit}.");

        if (account.Balance < request.Amount)
            throw new InsufficientFundsException("Insufficient funds for this withdrawal.");

        account.Balance  -= request.Amount;
        account.UpdatedAt = DateTime.UtcNow;

        var transaction = BuildTransaction(
            type:             TransactionType.Withdrawal,
            sourceAccountId:  account.Id,
            destAccountId:    null,
            amount:           request.Amount,
            originalCurrency: account.Currency,
            commission:       0m,
            exchangeRate:     1m,
            convertedAmount:  request.Amount,
            destCurrency:     account.Currency,
            idempotencyKey:   idempotencyKey,
            correlationId:    correlationId);

        _db.Transactions.Add(transaction);
        await _db.SaveChangesAsync();

        return _mapper.Map<TransactionResponse>(transaction);
    }

    // ─────────────────────────────────────────────────────────────────────────
    // TRANSFER
    // ─────────────────────────────────────────────────────────────────────────
    public async Task<TransactionResponse> TransferAsync(
        Guid userId, TransferRequest request, Guid idempotencyKey, Guid correlationId)
    {
        // 1. Fetch accounts
        var source = await _db.Accounts.FindAsync(request.SourceAccountId)
            ?? throw new NotFoundException("Source account", request.SourceAccountId);
        var destination = await _db.Accounts.FindAsync(request.DestinationAccountId)
            ?? throw new NotFoundException("Destination account", request.DestinationAccountId);

        // 2. Validate active
        if (source.Status != AccountStatus.Active)
            throw new InactiveAccountException("Source account is not active.");
        if (destination.Status != AccountStatus.Active)
            throw new InactiveAccountException("Destination account is not active.");

        // 3. Source must belong to current user
        if (source.UserId != userId)
            throw new UnauthorizedTenantException("Access denied to the source account.");

        // 4. Tenant config (commission, rates, limit)
        var tenant = await GetTenantConfigAsync();

        // 5. Validate max limit
        if (request.Amount > tenant.MaxTransactionLimit)
            throw new DomainException($"Amount exceeds the maximum transaction limit of {tenant.MaxTransactionLimit}.");

        // 6. Commission
        var commission = tenant.CommissionType switch
        {
            CommissionType.Fixed      => tenant.CommissionValue,
            CommissionType.Percentage => request.Amount * (tenant.CommissionValue / 100m),
            _                         => 0m
        };
        var totalDebit = request.Amount + commission;

        // 7. Validate balance covers amount + commission
        if (source.Balance < totalDebit)
            throw new InsufficientFundsException(
                $"Insufficient funds. Required: {totalDebit:F2}, Available: {source.Balance:F2}.");

        // 8. Exchange rate (same currency → rate=1, convertedAmount=amount)
        decimal rate            = 1m;
        decimal convertedAmount = request.Amount;

        if (source.Currency != destination.Currency)
        {
            var rateEntry = tenant.ExchangeRates.FirstOrDefault(r =>
                r.From == source.Currency.ToString() &&
                r.To   == destination.Currency.ToString())
                ?? throw new DomainException(
                    $"EXCHANGE_RATE_NOT_FOUND: No rate configured for {source.Currency} → {destination.Currency}.");

            rate            = rateEntry.Rate;
            convertedAmount = request.Amount * rate;
        }

        // 9. Execute atomically
        using var dbTxn = await _db.Database.BeginTransactionAsync();
        try
        {
            source.Balance       -= totalDebit;
            source.UpdatedAt      = DateTime.UtcNow;
            destination.Balance  += convertedAmount;
            destination.UpdatedAt = DateTime.UtcNow;

            var transaction = BuildTransaction(
                type:             TransactionType.Transfer,
                sourceAccountId:  source.Id,
                destAccountId:    destination.Id,
                amount:           request.Amount,
                originalCurrency: source.Currency,
                commission:       commission,
                exchangeRate:     rate,
                convertedAmount:  convertedAmount,
                destCurrency:     destination.Currency,
                idempotencyKey:   idempotencyKey,
                correlationId:    correlationId);

            _db.Transactions.Add(transaction);
            await _db.SaveChangesAsync();
            await dbTxn.CommitAsync();

            // 10. Webhook fire-and-forget
            if (!string.IsNullOrEmpty(tenant.WebhookUrl))
            {
                _ = _webhook.SendAsync(tenant.WebhookUrl, new
                {
                    eventType     = "transfer.completed",
                    transactionId = transaction.Id,
                    amount        = convertedAmount,
                    currency      = destination.Currency.ToString(),
                    timestamp     = DateTime.UtcNow
                });
            }

            return _mapper.Map<TransactionResponse>(transaction);
        }
        catch
        {
            await dbTxn.RollbackAsync();
            throw;
        }
    }

    // ─────────────────────────────────────────────────────────────────────────
    // HISTORY
    // ─────────────────────────────────────────────────────────────────────────
    public async Task<PagedResponse<TransactionResponse>> GetTransactionsAsync(
        Guid accountId, Guid userId, TransactionFilter filter)
    {
        IQueryable<Transaction> query;

        if (accountId == Guid.Empty)
        {
            // Return all transactions touching any account owned by this user
            var userAccountIds = await _db.Accounts.AsNoTracking()
                .Where(a => a.UserId == userId)
                .Select(a => a.Id)
                .ToListAsync();

            query = _db.Transactions.AsNoTracking()
                .Where(t =>
                    (t.SourceAccountId.HasValue && userAccountIds.Contains(t.SourceAccountId.Value)) ||
                    (t.DestAccountId.HasValue   && userAccountIds.Contains(t.DestAccountId.Value)));
        }
        else
        {
            query = _db.Transactions.AsNoTracking()
                .Where(t => t.SourceAccountId == accountId || t.DestAccountId == accountId);
        }

        if (filter.Type.HasValue)
            query = query.Where(t => t.Type == filter.Type.Value);

        if (filter.From.HasValue)
            query = query.Where(t => t.CreatedAt >= filter.From.Value);

        if (filter.To.HasValue)
            query = query.Where(t => t.CreatedAt <= filter.To.Value);

        var total    = await query.CountAsync();
        var pageSize = Math.Min(Math.Max(filter.PageSize, 1), 100);

        var items = await query
            .OrderByDescending(t => t.CreatedAt)
            .Skip((filter.Page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        return new PagedResponse<TransactionResponse>
        {
            Data     = _mapper.Map<IEnumerable<TransactionResponse>>(items),
            Page     = filter.Page,
            PageSize = pageSize,
            Total    = total
        };
    }

    // ─────────────────────────────────────────────────────────────────────────
    // Helpers
    // ─────────────────────────────────────────────────────────────────────────
    private async Task<Models.Tenant> GetTenantConfigAsync()
    {
        return await _centralDb.Tenants.AsNoTracking()
            .FirstOrDefaultAsync(t => t.Id == _tenantContext.TenantId)
            ?? throw new DomainException("Tenant configuration not found.");
    }

    private static Transaction BuildTransaction(
        TransactionType type,
        Guid?           sourceAccountId,
        Guid?           destAccountId,
        decimal         amount,
        CurrencyType    originalCurrency,
        decimal         commission,
        decimal         exchangeRate,
        decimal         convertedAmount,
        CurrencyType    destCurrency,
        Guid            idempotencyKey,
        Guid            correlationId)
    {
        return new Transaction
        {
            Id               = Guid.NewGuid(),
            Type             = type,
            SourceAccountId  = sourceAccountId,
            DestAccountId    = destAccountId,
            OriginalAmount   = amount,
            OriginalCurrency = originalCurrency,
            Commission       = commission,
            ExchangeRate     = exchangeRate,
            ConvertedAmount  = convertedAmount,
            DestCurrency     = destCurrency,
            Status           = TransactionStatus.Success,
            IdempotencyKey   = idempotencyKey.ToString(),
            CorrelationId    = correlationId.ToString(),
            CreatedAt        = DateTime.UtcNow
        };
    }
}
