namespace Vortex.Interfaces;

public interface IDiscordNotificationService
{
    Task SendAsync(string title, string description, int color, Dictionary<string, string>? fields = null);
}
