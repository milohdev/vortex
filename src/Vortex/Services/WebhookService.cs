namespace Vortex.Services;

public class WebhookService
{
    private readonly HttpClient _http;

    public WebhookService(HttpClient http) => _http = http;

    public async Task SendAsync(string url, object payload)
        => await _http.PostAsJsonAsync(url, payload);
}
