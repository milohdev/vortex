using Vortex.DTOs.Response;

namespace Vortex.Interfaces;

public interface IAssistantService
{
    Task<AssistantChatResponse> ChatAsync(Guid userId, string message);
}
