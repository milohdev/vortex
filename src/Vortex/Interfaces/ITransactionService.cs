using Vortex.DTOs.Request;
using Vortex.DTOs.Response;

namespace Vortex.Interfaces;

public interface ITransactionService
{
    Task<TransactionResponse>       DepositAsync(Guid userId, DepositRequest request, Guid idempotencyKey, Guid correlationId);
    Task<TransactionResponse>       WithdrawAsync(Guid userId, WithdrawRequest request, Guid idempotencyKey, Guid correlationId);
    Task<TransactionResponse>       TransferAsync(Guid userId, TransferRequest request, Guid idempotencyKey, Guid correlationId);
    Task<PagedTransactionsResponse> GetTransactionsAsync(GetTransactionsRequest request, Guid userId, string role);
}
