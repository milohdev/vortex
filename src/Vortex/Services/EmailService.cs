using System.Text.Json;
using Vortex.Interfaces;

namespace Vortex.Services;

public class EmailService : IEmailService
{
    private readonly HttpClient _httpClient;
    private readonly string     _apiKey;

    public EmailService(HttpClient httpClient, IConfiguration config)
    {
        _httpClient = httpClient;
        _apiKey     = config["Resend:ApiKey"] ?? "";
    }

    public async Task SendAsync(string to, string subject, string htmlBody)
    {
        if (string.IsNullOrEmpty(_apiKey)) return;

        try
        {
            var request = new HttpRequestMessage(HttpMethod.Post, "https://api.resend.com/emails");
            request.Headers.Add("Authorization", $"Bearer {_apiKey}");
            request.Content = new StringContent(
                JsonSerializer.Serialize(new
                {
                    from    = "Vortex BankOS <onboarding@resend.dev>",
                    to      = new[] { to },
                    subject,
                    html    = htmlBody
                }),
                System.Text.Encoding.UTF8,
                "application/json"
            );
            await _httpClient.SendAsync(request);
        }
        catch
        {
            // Fire-and-forget — no romper la operación si el email falla
        }
    }
}
