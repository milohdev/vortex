using AutoMapper;
using Microsoft.EntityFrameworkCore;
using Vortex.Analytics;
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
    private readonly TenantDbContext       _db;
    private readonly ITenantContext        _tenantContext;
    private readonly VortexDbContext       _centralDb;
    private readonly TenantDataSourceCache _dataSourceCache;
    private readonly WebhookService        _webhook;
    private readonly IMapper               _mapper;
    private readonly IEmailService         _email;
    private readonly IDiscordNotificationService _discord;

    public TransactionService(
        TenantDbContext       db,
        ITenantContext        tenantContext,
        VortexDbContext       centralDb,
        TenantDataSourceCache dataSourceCache,
        WebhookService        webhook,
        IMapper               mapper,
        IEmailService         email,
        IDiscordNotificationService discord)
    {
        _db              = db;
        _tenantContext   = tenantContext;
        _centralDb       = centralDb;
        _dataSourceCache = dataSourceCache;
        _webhook         = webhook;
        _mapper          = mapper;
        _email           = email;
        _discord         = discord;
    }

    public async Task<TransactionResponse> DepositAsync(
        Guid userId, Guid accountId, DepositRequest request, Guid idempotencyKey, Guid correlationId, string role)
    {
        var account = await _db.Accounts.FindAsync(accountId)
            ?? throw new NotFoundException("Account", accountId);

        if (account.Status != AccountStatus.Active)
            throw new InactiveAccountException("Account is not active.");

        var isAdmin = role.Equals("Administrador", StringComparison.OrdinalIgnoreCase);
        if (account.UserId != userId && !isAdmin)
            throw new UnauthorizedTenantException("Access denied to this account.");

        var tenant = await GetTenantConfigAsync();
        if (request.Amount > tenant.MaxTransactionLimit)
            throw new DomainException($"Amount exceeds the maximum transaction limit of {tenant.MaxTransactionLimit}.");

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
            correlationId:    correlationId,
            description:      request.Description);

        _db.Transactions.Add(transaction);
        await _db.SaveChangesAsync();

        var owner = await _db.Users.FindAsync(account.UserId);

        // Sentinel: user transaction history (last 24h)
        var since24h    = DateTime.UtcNow.AddHours(-24);
        var recentTxs   = await _db.Transactions
            .Where(t => t.DestAccountId == account.Id || t.SourceAccountId == account.Id)
            .Where(t => t.CreatedAt >= since24h)
            .ToListAsync();
        var avgAmount  = recentTxs.Any() ? recentTxs.Average(t => (double)t.OriginalAmount) : (double)request.Amount;
        var currencies = string.Join(",", recentTxs.Select(t => t.OriginalCurrency.ToString()));

        if (owner is not null)
            _ = _email.SendAsync(
                owner.Email,
                "Depósito recibido",
                EmailTemplates.Deposit(owner.FirstName, request.Amount, account.Currency.ToString(), account.Balance));

        var discordMsgId = await _discord.SendAsync(
            "💰 Depósito Realizado",
            "Se acreditó un depósito en el tenant.",
            0x16A34A,
            new Dictionary<string, string>
            {
                { "Monto",       $"{request.Amount:N2} {account.Currency}" },
                { "Cuenta",      account.AccountNumber },
                { "Nuevo Saldo", $"{account.Balance:N2} {account.Currency}" }
            });

        _ = SentinelChannel.Writer.TryWrite(new TransactionEvent(
            TransactionId:     transaction.Id,
            TenantId:          _tenantContext.TenantId,
            TenantSlug:        _tenantContext.TenantSlug,
            AccountId:         account.Id,
            AccountNumber:     account.AccountNumber,
            TransactionType:   "deposit",
            Amount:            request.Amount,
            Currency:          account.Currency.ToString(),
            TenantMainCurrency: tenant.MainCurrency.ToString(),
            UserAvgAmount24h:  (decimal)avgAmount,
            UserTxCount24h:    recentTxs.Count,
            UserCurrencies24h: currencies,
            HourOfDay:         DateTime.UtcNow.Hour,
            WebhookMessageId:  discordMsgId ?? "",
            WebhookChannelId:  "",
            CreatedAt:         DateTime.UtcNow));

        return _mapper.Map<TransactionResponse>(transaction);
    }

    public async Task<TransactionResponse> WithdrawAsync(
        Guid userId, Guid accountId, WithdrawRequest request, Guid idempotencyKey, Guid correlationId, string role)
    {
        var account = await _db.Accounts.FindAsync(accountId)
            ?? throw new NotFoundException("Account", accountId);

        if (account.Status != AccountStatus.Active)
            throw new InactiveAccountException("Account is not active.");

        var isAdmin = role.Equals("Administrador", StringComparison.OrdinalIgnoreCase);
        if (account.UserId != userId && !isAdmin)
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
            correlationId:    correlationId,
            description:      request.Description);

        _db.Transactions.Add(transaction);
        await _db.SaveChangesAsync();

        var owner = await _db.Users.FindAsync(account.UserId);

        // Sentinel: user transaction history (last 24h)
        var since24h    = DateTime.UtcNow.AddHours(-24);
        var recentTxs   = await _db.Transactions
            .Where(t => t.DestAccountId == account.Id || t.SourceAccountId == account.Id)
            .Where(t => t.CreatedAt >= since24h)
            .ToListAsync();
        var avgAmount  = recentTxs.Any() ? recentTxs.Average(t => (double)t.OriginalAmount) : (double)request.Amount;
        var currencies = string.Join(",", recentTxs.Select(t => t.OriginalCurrency.ToString()));

        if (owner is not null)
            _ = _email.SendAsync(
                owner.Email,
                "Retiro realizado",
                EmailTemplates.Withdrawal(owner.FirstName, request.Amount, account.Currency.ToString(), account.Balance));

        var discordMsgId = await _discord.SendAsync(
            "🏧 Retiro Realizado",
            "Se procesó un retiro.",
            0xDC2626,
            new Dictionary<string, string>
            {
                { "Monto",       $"{request.Amount:N2} {account.Currency}" },
                { "Cuenta",      account.AccountNumber },
                { "Nuevo Saldo", $"{account.Balance:N2} {account.Currency}" }
            });

        _ = SentinelChannel.Writer.TryWrite(new TransactionEvent(
            TransactionId:     transaction.Id,
            TenantId:          _tenantContext.TenantId,
            TenantSlug:        _tenantContext.TenantSlug,
            AccountId:         account.Id,
            AccountNumber:     account.AccountNumber,
            TransactionType:   "withdrawal",
            Amount:            request.Amount,
            Currency:          account.Currency.ToString(),
            TenantMainCurrency: tenant.MainCurrency.ToString(),
            UserAvgAmount24h:  (decimal)avgAmount,
            UserTxCount24h:    recentTxs.Count,
            UserCurrencies24h: currencies,
            HourOfDay:         DateTime.UtcNow.Hour,
            WebhookMessageId:  discordMsgId ?? "",
            WebhookChannelId:  "",
            CreatedAt:         DateTime.UtcNow));

        return _mapper.Map<TransactionResponse>(transaction);
    }

    public async Task<TransactionResponse> TransferAsync(
        Guid userId, TransferRequest request, Guid idempotencyKey, Guid correlationId)
    {
        var source = await _db.Accounts.FindAsync(request.SourceAccountId)
            ?? throw new NotFoundException("Source account", request.SourceAccountId);
        var destination = await _db.Accounts.FindAsync(request.DestinationAccountId)
            ?? throw new NotFoundException("Destination account", request.DestinationAccountId);

        if (request.SourceAccountId == request.DestinationAccountId)
            throw new DomainException("SAME_ACCOUNT_TRANSFER: Source and destination accounts must be different.");

        if (source.Status != AccountStatus.Active)
            throw new InactiveAccountException("Source account is not active.");
        if (destination.Status == AccountStatus.Blocked)
            throw new DomainException("DESTINATION_ACCOUNT_BLOCKED: The destination account has been permanently blocked.");

        if (destination.Status == AccountStatus.Inactive)
            throw new DomainException("DESTINATION_ACCOUNT_INACTIVE: The destination account is inactive and cannot receive funds.");

        if (source.UserId != userId)
            throw new UnauthorizedTenantException("Access denied to the source account.");

        var tenant = await GetTenantConfigAsync();

        if (request.Amount > tenant.MaxTransactionLimit)
            throw new DomainException($"Amount exceeds the maximum transaction limit of {tenant.MaxTransactionLimit}.");

        var commission = tenant.CommissionType switch
        {
            CommissionType.Fixed      => tenant.CommissionValue,
            CommissionType.Percentage => request.Amount * (tenant.CommissionValue / 100m),
            _                         => 0m
        };
        var totalDebit = request.Amount + commission;

        if (source.Balance < totalDebit)
            throw new InsufficientFundsException(
                $"Insufficient funds. Required: {totalDebit:F2}, Available: {source.Balance:F2}.");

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
                correlationId:    correlationId,
                description:      request.Description);

            _db.Transactions.Add(transaction);
            await _db.SaveChangesAsync();
            await dbTxn.CommitAsync();

            var sourceUser = await _db.Users.FindAsync(source.UserId);
            if (sourceUser is not null)
                _ = _email.SendAsync(
                    sourceUser.Email,
                    "Transferencia enviada",
                    EmailTemplates.TransferSent(
                        sourceUser.FirstName,
                        request.Amount, source.Currency.ToString(),
                        commission, totalDebit, source.Balance,
                        destination.Id.ToString()));

            var destUser = await _db.Users.FindAsync(destination.UserId);
            if (destUser is not null)
                _ = _email.SendAsync(
                    destUser.Email,
                    "Transferencia recibida",
                    EmailTemplates.TransferReceived(
                        destUser.FirstName,
                        convertedAmount, destination.Currency.ToString(),
                        destination.Balance,
                        source.Id.ToString()));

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

            // Sentinel: user transaction history (last 24h) for source account
            var since24h  = DateTime.UtcNow.AddHours(-24);
            var recentTxs = await _db.Transactions
                .Where(t => t.SourceAccountId == source.Id || t.DestAccountId == source.Id)
                .Where(t => t.CreatedAt >= since24h)
                .ToListAsync();
            var avgAmount  = recentTxs.Any() ? recentTxs.Average(t => (double)t.OriginalAmount) : (double)request.Amount;
            var currencies = string.Join(",", recentTxs.Select(t => t.OriginalCurrency.ToString()));

            var discordMsgId = await _discord.SendAsync(
                "🔄 Transferencia Completada",
                "Transferencia procesada exitosamente.",
                0x4078FF,
                new Dictionary<string, string>
                {
                    { "Monto",            $"{request.Amount:N2} {source.Currency}" },
                    { "Comisión",         $"{commission:N2} {source.Currency}" },
                    { "Origen",           source.AccountNumber },
                    { "Destino",          destination.AccountNumber },
                    { "Tasa Cambio",      rate != 1m ? $"{rate:N4}" : "N/A" },
                    { "Monto Convertido", convertedAmount != request.Amount ? $"{convertedAmount:N2} {destination.Currency}" : "N/A" }
                });

            _ = SentinelChannel.Writer.TryWrite(new TransactionEvent(
                TransactionId:     transaction.Id,
                TenantId:          _tenantContext.TenantId,
                TenantSlug:        _tenantContext.TenantSlug,
                AccountId:         source.Id,
                AccountNumber:     source.AccountNumber,
                TransactionType:   "transfer",
                Amount:            request.Amount,
                Currency:          source.Currency.ToString(),
                TenantMainCurrency: tenant.MainCurrency.ToString(),
                UserAvgAmount24h:  (decimal)avgAmount,
                UserTxCount24h:    recentTxs.Count,
                UserCurrencies24h: currencies,
                HourOfDay:         DateTime.UtcNow.Hour,
                WebhookMessageId:  discordMsgId ?? "",
                WebhookChannelId:  "",
                CreatedAt:         DateTime.UtcNow));

            return _mapper.Map<TransactionResponse>(transaction);
        }
        catch
        {
            await dbTxn.RollbackAsync();
            throw;
        }
    }

    public async Task<CrossTenantTransferResponse> CrossTenantTransferAsync(
        Guid userId, CrossTenantTransferRequest request, Guid idempotencyKey, Guid correlationId)
    {
        // 1. Validate source account belongs to calling user
        var sourceAccount = await _db.Accounts.FindAsync(request.SourceAccountId)
            ?? throw new NotFoundException("Source account", request.SourceAccountId);

        if (sourceAccount.UserId != userId)
            throw new UnauthorizedTenantException("Access denied to the source account.");

        if (sourceAccount.Status != AccountStatus.Active)
            throw new InactiveAccountException("Source account is not active.");

        var sourceTenant = await GetTenantConfigAsync();

        if (request.Amount > sourceTenant.MaxTransactionLimit)
            throw new DomainException($"Amount exceeds the maximum transaction limit of {sourceTenant.MaxTransactionLimit}.");

        // 2. Find destination tenant by slug in central DB
        var destTenant = await _centralDb.Tenants
            .FirstOrDefaultAsync(t => t.Slug.ToLower() == request.DestTenantSlug.ToLower() && t.IsActive)
            ?? throw new NotFoundException($"Tenant '{request.DestTenantSlug}' not found or inactive.");

        if (destTenant.Id == _tenantContext.TenantId)
            throw new DomainException("SAME_TENANT: Use the regular transfer endpoint for same-tenant transfers.");

        // 3. Create dynamic TenantDbContext for destination tenant
        var destDataSource = _dataSourceCache.GetOrCreate(destTenant.ConnectionString);
        var destOpts = new DbContextOptionsBuilder<TenantDbContext>().UseNpgsql(destDataSource).Options;
        await using var destDb = new TenantDbContext(destOpts);

        // 4. Find destination account by account number
        var destAccount = await destDb.Accounts
            .FirstOrDefaultAsync(a => a.AccountNumber == request.DestAccountNumber)
            ?? throw new NotFoundException($"Account '{request.DestAccountNumber}' not found in tenant '{request.DestTenantSlug}'.");

        if (destAccount.Status == AccountStatus.Blocked)
            throw new DomainException("DESTINATION_ACCOUNT_BLOCKED: The destination account has been permanently blocked.");

        if (destAccount.Status != AccountStatus.Active)
            throw new DomainException("DESTINATION_ACCOUNT_INACTIVE: The destination account is inactive and cannot receive funds.");

        // 5. Calculate commission from source tenant
        var commission = sourceTenant.CommissionType switch
        {
            CommissionType.Fixed      => sourceTenant.CommissionValue,
            CommissionType.Percentage => request.Amount * (sourceTenant.CommissionValue / 100m),
            _                         => 0m
        };
        var totalDebit = request.Amount + commission;

        if (sourceAccount.Balance < totalDebit)
            throw new InsufficientFundsException(
                $"Insufficient funds. Required: {totalDebit:F2}, Available: {sourceAccount.Balance:F2}.");

        // 6. Apply exchange rate if currencies differ (using source tenant rates)
        decimal rate            = 1m;
        decimal convertedAmount = request.Amount;
        var     srcCurrency     = sourceAccount.Currency;
        var     destCurrency    = destAccount.Currency;

        if (srcCurrency != destCurrency)
        {
            var rateEntry = sourceTenant.ExchangeRates.FirstOrDefault(r =>
                r.From == srcCurrency.ToString() && r.To == destCurrency.ToString())
                ?? throw new DomainException(
                    $"EXCHANGE_RATE_NOT_FOUND: No rate configured for {srcCurrency} → {destCurrency}.");

            rate            = rateEntry.Rate;
            convertedAmount = request.Amount * rate;
        }

        // 7. Debit source account (in source tenant DB)
        using var srcTxn = await _db.Database.BeginTransactionAsync();
        try
        {
            sourceAccount.Balance   -= totalDebit;
            sourceAccount.UpdatedAt  = DateTime.UtcNow;

            _db.Transactions.Add(BuildTransaction(
                type:             TransactionType.Transfer,
                sourceAccountId:  sourceAccount.Id,
                destAccountId:    null,
                amount:           request.Amount,
                originalCurrency: srcCurrency,
                commission:       commission,
                exchangeRate:     rate,
                convertedAmount:  convertedAmount,
                destCurrency:     destCurrency,
                idempotencyKey:   idempotencyKey,
                correlationId:    correlationId,
                description:      request.Description));

            await _db.SaveChangesAsync();
            await srcTxn.CommitAsync();
        }
        catch
        {
            await srcTxn.RollbackAsync();
            throw;
        }

        // 8. Credit destination account (in destination tenant DB)
        using var destTxn = await destDb.Database.BeginTransactionAsync();
        try
        {
            destAccount.Balance   += convertedAmount;
            destAccount.UpdatedAt  = DateTime.UtcNow;

            destDb.Transactions.Add(new Transaction
            {
                Id               = Guid.NewGuid(),
                Type             = TransactionType.Transfer,
                SourceAccountId  = null,
                DestAccountId    = destAccount.Id,
                OriginalAmount   = convertedAmount,
                OriginalCurrency = destCurrency,
                Commission       = 0m,
                ExchangeRate     = rate,
                ConvertedAmount  = convertedAmount,
                DestCurrency     = destCurrency,
                Status           = TransactionStatus.Success,
                Description      = request.Description,
                IdempotencyKey   = Guid.NewGuid().ToString(),
                CorrelationId    = correlationId.ToString(),
                CreatedAt        = DateTime.UtcNow
            });

            await destDb.SaveChangesAsync();
            await destTxn.CommitAsync();
        }
        catch (Exception ex)
        {
            await destTxn.RollbackAsync();
            // Source was already debited — alert via Discord so ops can compensate manually
            _ = _discord.SendAsync(
                "⚠️ Cross-Tenant Credit Failed — Manual Intervention Required",
                $"Source account {sourceAccount.AccountNumber} was debited {totalDebit:N2} {srcCurrency} but credit to {request.DestAccountNumber} at {request.DestTenantSlug} FAILED: {ex.Message}",
                0xFF0000,
                new Dictionary<string, string>
                {
                    { "CorrelationId", correlationId.ToString() },
                    { "Monto",         $"{totalDebit:N2} {srcCurrency}" },
                    { "Origen",        sourceAccount.AccountNumber },
                    { "Destino",       request.DestAccountNumber }
                });
            throw new DomainException("CROSS_TENANT_CREDIT_FAILED: Transfer debited from source but credit to destination failed. Our team has been notified.");
        }

        // 9. Record in central DB
        var record = new CrossTenantTransfer
        {
            Id                = Guid.NewGuid(),
            SourceTenantId    = _tenantContext.TenantId,
            SourceAccountId   = sourceAccount.Id,
            DestTenantId      = destTenant.Id,
            DestAccountNumber = destAccount.AccountNumber,
            Amount            = request.Amount,
            SourceCurrency    = srcCurrency.ToString(),
            DestCurrency      = destCurrency.ToString(),
            ExchangeRate      = rate != 1m ? rate : null,
            Commission        = commission > 0m ? commission : null,
            Status            = "success",
            Description       = request.Description,
            CreatedAt         = DateTime.UtcNow
        };

        _centralDb.CrossTenantTransfers.Add(record);
        await _centralDb.SaveChangesAsync();

        // 10. Notify both parties
        var srcUser = await _db.Users.FindAsync(sourceAccount.UserId);
        if (srcUser is not null)
            _ = _email.SendAsync(
                srcUser.Email,
                "Transferencia interbancaria enviada",
                EmailTemplates.CrossTenantTransferSent(
                    srcUser.FirstName, request.Amount, srcCurrency.ToString(),
                    commission, totalDebit, sourceAccount.Balance,
                    destAccount.AccountNumber, destTenant.Name));

        var destUser = await destDb.Users.FindAsync(destAccount.UserId);
        if (destUser is not null)
            _ = _email.SendAsync(
                destUser.Email,
                "Transferencia interbancaria recibida",
                EmailTemplates.CrossTenantTransferReceived(
                    destUser.FirstName, convertedAmount, destCurrency.ToString(),
                    destAccount.Balance, sourceAccount.AccountNumber, sourceTenant.Name));

        _ = _discord.SendAsync(
            "🌐 Transferencia Cross-Tenant Completada",
            "Transferencia interbancaria procesada exitosamente.",
            0x7C3AED,
            new Dictionary<string, string>
            {
                { "Banco Origen",     sourceTenant.Name },
                { "Banco Destino",    destTenant.Name },
                { "Monto",            $"{request.Amount:N2} {srcCurrency}" },
                { "Comisión",         $"{commission:N2} {srcCurrency}" },
                { "Tasa de Cambio",   rate != 1m ? $"{rate:N6}" : "N/A" },
                { "Monto Convertido", rate != 1m ? $"{convertedAmount:N2} {destCurrency}" : "N/A" },
                { "Cuenta Destino",   destAccount.AccountNumber }
            });

        return new CrossTenantTransferResponse
        {
            Id               = record.Id,
            Type             = "cross_tenant_transfer",
            SourceAccountId  = sourceAccount.Id,
            DestAccountId    = null,
            OriginalAmount   = request.Amount,
            OriginalCurrency = srcCurrency,
            ConvertedAmount  = rate != 1m ? convertedAmount : null,
            DestCurrency     = destCurrency,
            ExchangeRate     = rate != 1m ? rate : null,
            Commission       = commission,
            Status           = "success",
            Description      = request.Description,
            CreatedAt        = record.CreatedAt,
            DestTenantName   = destTenant.Name,
            DestAccountNumber = destAccount.AccountNumber
        };
    }

    // ── Historia ─────────────────────────────────────────────────────────────
    public async Task<PagedTransactionsResponse> GetTransactionsAsync(
        GetTransactionsRequest request, Guid userId, string role)
    {
        var query = _db.Transactions.AsNoTracking().AsQueryable();

        if (role.Equals("Cliente", StringComparison.OrdinalIgnoreCase))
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

        var total    = await query.CountAsync();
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

    // ── Helpers ───────────────────────────────────────────────────────────────
    private async Task<Models.Tenant> GetTenantConfigAsync()
    {
        return await _centralDb.Tenants.AsNoTracking()
            .FirstOrDefaultAsync(t => t.Id == _tenantContext.TenantId)
            ?? throw new DomainException("Tenant configuration not found.");
    }

    private static Transaction BuildTransaction(
        TransactionType type, Guid? sourceAccountId, Guid? destAccountId,
        decimal amount, Currency originalCurrency, decimal commission,
        decimal exchangeRate, decimal convertedAmount, Currency destCurrency,
        Guid idempotencyKey, Guid correlationId, string? description = null)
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
            Description      = description,
            IdempotencyKey   = idempotencyKey.ToString(),
            CorrelationId    = correlationId.ToString(),
            CreatedAt        = DateTime.UtcNow
        };
    }
}