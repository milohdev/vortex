using Vortex.DTOs.Request;
using Vortex.DTOs.Response;

namespace Vortex.Interfaces;

public interface IAuthService
{
    Task<LoginResponse> LoginAsync(LoginRequest request);
    Task<RegisterResponse> RegisterAsync(RegisterRequest request);
    Task ChangePasswordAsync(Guid userId, ChangePasswordRequest request);
}
