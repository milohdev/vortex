using Vortex.DTOs.Request;
using Vortex.DTOs.Response;

namespace Vortex.Interfaces;

public interface ICorrespondentService
{
    Task<CorrespondentCodeResponse> GenerateCodeAsync(Guid userId, GenerateCodeRequest request);
    Task<CodeDetailsResponse>       GetCodeDetailsAsync(string pin);
    Task<TransactionResponse>       ProcessCodeAsync(Guid cajeroId, ProcessCodeRequest request);
}
