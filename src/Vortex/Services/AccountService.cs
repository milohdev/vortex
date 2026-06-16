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

public class AccountService : IAccountService
{
    private readonly TenantDbContext _db;
    private readonly ITenantContext  _tenantContext;
    private readonly IMapper         _mapper;
    private readonly IAuditService   _auditService;

    public AccountService(TenantDbContext db, ITenantContext tenantContext, IMapper mapper, IAuditService auditService)
    {
        _db            = db;
        _tenantContext = tenantContext;
        _mapper        = mapper;
        _auditService  = auditService;
    }

    public async Task<AccountResponse> CreateAccountAsync(CreateAccountRequest request)
    {
        var user = await _db.Users.FirstOrDefaultAsync(u => u.DocumentNumber == request.DocumentNumber && u.IsActive);
        if (user is null)
            throw new NotFoundException("User", request.DocumentNumber);

        var count         = await _db.Accounts.CountAsync();
        var accountNumber = $"ACC-{(count + 1):D10}";

        var account = new Account
        {
            Id            = Guid.NewGuid(),
            UserId        = user.Id,
            AccountNumber = accountNumber,
            Currency      = request.Currency,
            Balance       = 0m,
            Status        = AccountStatus.Active,
            CreatedAt     = DateTime.UtcNow,
            UpdatedAt     = DateTime.UtcNow
        };

        _db.Accounts.Add(account);
        await _db.SaveChangesAsync();

        await _auditService.LogAsync(
            tenantId:      _tenantContext.TenantId.ToString(),
            action:        "account.created",
            entityType:    "Account",
            entityId:      account.Id.ToString(),
            userId:        account.UserId.ToString(),
            correlationId: null,
            payload:       new { account.AccountNumber, account.Currency });

        return _mapper.Map<AccountResponse>(account);
    }

    public async Task<IEnumerable<AccountResponse>> GetAccountsAsync(Guid requestingUserId, bool isAdmin)
    {
        var query = _db.Accounts.AsNoTracking();
        if (isAdmin)
            query = query.Include(a => a.User);
        else
            query = query.Where(a => a.UserId == requestingUserId);

        var accounts = await query.OrderBy(a => a.CreatedAt).ToListAsync();
        return _mapper.Map<IEnumerable<AccountResponse>>(accounts);
    }

    public async Task<AccountResponse> GetAccountAsync(Guid accountId, Guid requestingUserId, bool isAdmin)
    {
        var account = await _db.Accounts.AsNoTracking()
            .FirstOrDefaultAsync(a => a.Id == accountId)
            ?? throw new NotFoundException("Account", accountId);

        if (!isAdmin && account.UserId != requestingUserId)
            throw new UnauthorizedTenantException("Access denied to this account.");

        return _mapper.Map<AccountResponse>(account);
    }

    public async Task<AccountResponse> DeactivateAccountAsync(Guid accountId)
    {
        var account = await _db.Accounts.FindAsync(accountId)
            ?? throw new NotFoundException("Account", accountId);

        if (account.Status == AccountStatus.Blocked)
            throw new DomainException("Blocked accounts cannot be modified.");

        account.Status    = AccountStatus.Inactive;
        account.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();

        await _auditService.LogAsync(
            tenantId:   _tenantContext.TenantId.ToString(),
            action:     "account.deactivated",
            entityType: "Account",
            entityId:   account.Id.ToString());

        return _mapper.Map<AccountResponse>(account);
    }

    public async Task<AccountResponse> ActivateAccountAsync(Guid accountId)
    {
        var account = await _db.Accounts.FindAsync(accountId)
            ?? throw new NotFoundException("Account", accountId);

        if (account.Status != AccountStatus.Inactive)
            throw new DomainException("Only inactive accounts can be reactivated.");

        account.Status    = AccountStatus.Active;
        account.UpdatedAt = DateTime.UtcNow;
        _db.Entry(account).Property(a => a.Status).IsModified    = true;
        _db.Entry(account).Property(a => a.UpdatedAt).IsModified = true;
        await _db.SaveChangesAsync();

        return _mapper.Map<AccountResponse>(account);
    }

    public async Task<AccountLookupResponse> GetAccountByNumberAsync(string accountNumber)
    {
        var account = await _db.Accounts
            .AsNoTracking()
            .Include(a => a.User)
            .FirstOrDefaultAsync(a => a.AccountNumber == accountNumber)
            ?? throw new NotFoundException("Account", accountNumber);

        return new AccountLookupResponse
        {
            Id            = account.Id,
            AccountNumber = account.AccountNumber,
            Currency      = account.Currency.ToString(),
            HolderName    = $"{account.User.FirstName} {account.User.LastName}",
            Status        = account.Status.ToString(),
        };
    }

    public async Task<AccountResponse> BlockAccountAsync(Guid accountId)
    {
        var account = await _db.Accounts.FindAsync(accountId)
            ?? throw new NotFoundException("Account", accountId);

        if (account.Status == AccountStatus.Blocked)
            throw new DomainException("Account is already blocked.");

        account.Status    = AccountStatus.Blocked;
        account.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();

        await _auditService.LogAsync(
            tenantId:   _tenantContext.TenantId.ToString(),
            action:     "account.blocked",
            entityType: "Account",
            entityId:   account.Id.ToString());

        return _mapper.Map<AccountResponse>(account);
    }
}
