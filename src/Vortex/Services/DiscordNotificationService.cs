using System.Text;
using System.Text.Json;
using Vortex.Interfaces;

namespace Vortex.Services;

public class DiscordNotificationService : IDiscordNotificationService
{
    private readonly HttpClient _httpClient;
    private readonly string     _webhookUrl;

    public DiscordNotificationService(HttpClient httpClient, IConfiguration config)
    {
        _httpClient = httpClient;
        _webhookUrl = config["Discord:WebhookUrl"] ?? "";
    }

    public async Task SendAsync(string title, string description, int color, Dictionary<string, string>? fields = null)
    {
        if (string.IsNullOrEmpty(_webhookUrl)) return;

        try
        {
            var embedFields = fields?.Select(f => new { name = f.Key, value = f.Value, inline = true }).ToArray();

            var payload = new
            {
                embeds = new[]
                {
                    new
                    {
                        title,
                        description,
                        color,
                        fields    = embedFields,
                        footer    = new { text = "🏦 Vortex BankOS", icon_url = "" },
                        timestamp = DateTime.UtcNow.ToString("o")
                    }
                }
            };

            var json    = JsonSerializer.Serialize(payload);
            var content = new StringContent(json, Encoding.UTF8, "application/json");
            await _httpClient.PostAsync(_webhookUrl, content);
        }
        catch { }
    }
}
