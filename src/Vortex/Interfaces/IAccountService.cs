using Vortex.DTOs.Request;
using Vortex.DTOs.Response;

namespace Vortex.Interfaces;

public interface IAccountService
{
    Task<AccountResponse>              CreateAccountAsync(CreateAccountRequest request);
    Task<IEnumerable<AccountResponse>> GetAccountsAsync(Guid requestingUserId, bool isAdmin);
    Task<AccountResponse>              GetAccountAsync(Guid accountId, Guid requestingUserId, bool isAdmin);
    Task<AccountResponse>              DeactivateAccountAsync(Guid accountId);
    Task<AccountResponse>              ActivateAccountAsync(Guid accountId);
    Task<AccountResponse>              BlockAccountAsync(Guid accountId);
    Task<AccountLookupResponse>        GetAccountByNumberAsync(string accountNumber);
}
