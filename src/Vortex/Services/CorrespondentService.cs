using Microsoft.EntityFrameworkCore;
using Vortex.Data;
using Vortex.DTOs.Request;
using Vortex.DTOs.Response;
using Vortex.Enums;
using Vortex.Exceptions;
using Vortex.Interfaces;
using Vortex.Models;

namespace Vortex.Services;

public class CorrespondentService : ICorrespondentService
{
    private readonly TenantDbContext              _db;
    private readonly IDiscordNotificationService  _discord;

    public CorrespondentService(TenantDbContext db, IDiscordNotificationService discord)
    {
        _db      = db;
        _discord = discord;
    }

    public async Task<CorrespondentCodeResponse> GenerateCodeAsync(Guid userId, GenerateCodeRequest request)
    {
        if (request.Amount <= 0)
            throw new DomainException("El monto debe ser mayor a cero.");

        if (request.Type != "deposit" && request.Type != "withdrawal")
            throw new DomainException("El tipo debe ser 'deposit' o 'withdrawal'.");

        var account = await _db.Accounts.FirstOrDefaultAsync(a => a.Id == request.AccountId && a.UserId == userId)
            ?? throw new NotFoundException("Account", request.AccountId);

        if (account.Status != AccountStatus.Active)
            throw new InactiveAccountException("La cuenta no está activa.");

        if (request.Type == "withdrawal" && account.Balance < request.Amount)
            throw new InsufficientFundsException("Saldo insuficiente para generar el código.");

        // Invalidate any prior active codes for this account
        var old = await _db.CorrespondentCodes
            .Where(c => c.AccountId == request.AccountId && !c.IsUsed && c.ExpiresAt > DateTime.UtcNow)
            .ToListAsync();
        foreach (var c in old)
            c.IsUsed = true;

        var pin       = GeneratePin();
        var expiresAt = DateTime.UtcNow.AddMinutes(30);

        var code = new CorrespondentCode
        {
            Id        = Guid.NewGuid(),
            Pin       = pin,
            UserId    = userId,
            AccountId = request.AccountId,
            Amount    = request.Amount,
            Type      = request.Type,
            IsUsed    = false,
            ExpiresAt = expiresAt,
            CreatedAt = DateTime.UtcNow,
        };

        _db.CorrespondentCodes.Add(code);
        await _db.SaveChangesAsync();

        return new CorrespondentCodeResponse
        {
            Pin       = pin,
            Amount    = request.Amount,
            Type      = request.Type,
            ExpiresAt = expiresAt,
        };
    }

    public async Task<CodeDetailsResponse> GetCodeDetailsAsync(string pin)
    {
        var code = await _db.CorrespondentCodes
            .Include(c => c.User)
            .Include(c => c.Account)
            .FirstOrDefaultAsync(c => c.Pin == pin && !c.IsUsed && c.ExpiresAt > DateTime.UtcNow)
            ?? throw new NotFoundException("Code", pin);

        return new CodeDetailsResponse
        {
            Pin           = code.Pin,
            ClientName    = $"{code.User!.FirstName} {code.User.LastName}".Trim(),
            AccountNumber = code.Account!.AccountNumber,
            Amount        = code.Amount,
            Type          = code.Type,
            ExpiresAt     = code.ExpiresAt,
        };
    }

    public async Task<TransactionResponse> ProcessCodeAsync(Guid cajeroId, ProcessCodeRequest request)
    {
        var code = await _db.CorrespondentCodes
            .Include(c => c.User)
            .Include(c => c.Account)
            .FirstOrDefaultAsync(c => c.Pin == request.Pin && !c.IsUsed && c.ExpiresAt > DateTime.UtcNow)
            ?? throw new NotFoundException("Code", request.Pin);

        var account = code.Account!;

        if (account.Status != AccountStatus.Active)
            throw new InactiveAccountException("La cuenta no está activa.");

        if (code.Type == "withdrawal" && account.Balance < code.Amount)
            throw new InsufficientFundsException("Saldo insuficiente para procesar el retiro.");

        if (code.Type == "deposit")
            account.Balance += code.Amount;
        else
            account.Balance -= code.Amount;

        account.UpdatedAt = DateTime.UtcNow;

        var txType = code.Type == "deposit" ? TransactionType.Deposit : TransactionType.Withdrawal;

        var transaction = new Transaction
        {
            Id               = Guid.NewGuid(),
            Type             = txType,
            Status           = TransactionStatus.Success,
            OriginalAmount   = code.Amount,
            OriginalCurrency = account.Currency,
            ConvertedAmount  = code.Amount,
            DestCurrency     = account.Currency,
            ExchangeRate     = 1m,
            Commission       = 0m,
            SourceAccountId  = txType == TransactionType.Withdrawal ? account.Id : null,
            DestAccountId    = txType == TransactionType.Deposit    ? account.Id : null,
            Description      = $"Corresponsal bancario — cajero {cajeroId}",
            IdempotencyKey   = Guid.NewGuid().ToString(),
            CorrelationId    = Guid.NewGuid().ToString(),
            CreatedAt        = DateTime.UtcNow,
        };

        code.IsUsed = true;

        _db.Transactions.Add(transaction);
        await _db.SaveChangesAsync();

        var cajeroUser = await _db.Users.FindAsync(cajeroId);
        var isDeposit  = code.Type == "deposit";
        _ = _discord.SendAsync(
            isDeposit ? "💰 Depósito por Corresponsal" : "🏧 Retiro por Corresponsal",
            "Transacción procesada por cajero correspondiente",
            isDeposit ? 0x16A34A : 0xDC2626,
            new Dictionary<string, string>
            {
                ["Cliente"]   = $"{code.User!.FirstName} {code.User.LastName}".Trim(),
                ["Cuenta"]    = account.AccountNumber,
                ["Monto"]     = $"${transaction.OriginalAmount:F2} {transaction.OriginalCurrency}",
                ["Cajero"]    = cajeroUser != null
                                    ? $"{cajeroUser.FirstName} {cajeroUser.LastName}".Trim()
                                    : cajeroId.ToString(),
                ["PIN usado"] = request.Pin,
            });

        return new TransactionResponse
        {
            Id               = transaction.Id,
            Type             = transaction.Type.ToString(),
            SourceAccountId  = transaction.SourceAccountId,
            DestAccountId    = transaction.DestAccountId,
            OriginalAmount   = transaction.OriginalAmount,
            OriginalCurrency = transaction.OriginalCurrency,
            ConvertedAmount  = transaction.ConvertedAmount,
            DestCurrency     = transaction.DestCurrency,
            ExchangeRate     = transaction.ExchangeRate,
            Commission       = transaction.Commission,
            Status           = transaction.Status.ToString(),
            Description      = transaction.Description,
            CreatedAt        = transaction.CreatedAt,
        };
    }

    private static string GeneratePin()
    {
        return Random.Shared.Next(100_000, 999_999).ToString();
    }
}
