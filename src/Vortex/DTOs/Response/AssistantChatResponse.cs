namespace Vortex.DTOs.Response;

public class AssistantChatResponse
{
    public string   Reply     { get; set; } = string.Empty;
    public DateTime Timestamp { get; set; } = DateTime.UtcNow;
}
