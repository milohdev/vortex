namespace Vortex.Interfaces;

public interface IDiscordNotificationService
{
    Task<string?> SendAsync(string title, string description, int color, Dictionary<string, string>? fields = null);
}
