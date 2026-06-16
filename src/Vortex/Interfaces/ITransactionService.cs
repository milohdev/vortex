using Vortex.DTOs.Request;
using Vortex.DTOs.Response;

namespace Vortex.Interfaces;

public interface ITransactionService
{
    Task<TransactionResponse>          DepositAsync(Guid userId, Guid accountId, DepositRequest request, Guid idempotencyKey, Guid correlationId, string role);
    Task<TransactionResponse>          WithdrawAsync(Guid userId, Guid accountId, WithdrawRequest request, Guid idempotencyKey, Guid correlationId, string role);
    Task<TransactionResponse>          TransferAsync(Guid userId, TransferRequest request, Guid idempotencyKey, Guid correlationId);
    Task<CrossTenantTransferResponse>  CrossTenantTransferAsync(Guid userId, CrossTenantTransferRequest request, Guid idempotencyKey, Guid correlationId);
    Task<PagedTransactionsResponse>    GetTransactionsAsync(GetTransactionsRequest request, Guid userId, string role);
}
