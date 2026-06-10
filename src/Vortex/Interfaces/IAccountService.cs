using Vortex.DTOs.Request;
using Vortex.DTOs.Response;

namespace Vortex.Interfaces;

public interface IAccountService
{
    Task<AccountResponse>              CreateAccountAsync(Guid userId, CreateAccountRequest request);
    Task<AccountResponse>              GetAccountAsync(Guid accountId, Guid userId);
    Task<IEnumerable<AccountResponse>> GetUserAccountsAsync(Guid userId);
}
