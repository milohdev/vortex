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

    public async Task<string?> SendAsync(string title, string description, int color, Dictionary<string, string>? fields = null)
    {
        if (string.IsNullOrEmpty(_webhookUrl)) return null;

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

            // ?wait=true makes Discord return the message object (with its id)
            var response = await _httpClient.PostAsync(_webhookUrl + "?wait=true", content);
            if (response.IsSuccessStatusCode)
            {
                var body = await response.Content.ReadAsStringAsync();
                using var doc = JsonDocument.Parse(body);
                if (doc.RootElement.TryGetProperty("id", out var idProp))
                    return idProp.GetString();
            }
        }
        catch { }

        return null;
    }
}
