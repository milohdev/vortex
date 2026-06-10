namespace Vortex.Services;

public class WebhookService
{
    private readonly HttpClient _httpClient;

    public WebhookService(HttpClient httpClient) => _httpClient = httpClient;

    public async Task SendAsync(string url, object payload)
    {
        try
        {
            await _httpClient.PostAsJsonAsync(url, payload);
        }
        catch
        {
            // Fire-and-forget — webhook failures never propagate to the caller.
        }
    }
}
