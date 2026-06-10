namespace Vortex.Services;

public class WebhookService
{
    private readonly HttpClient _httpClient;

    public WebhookService(HttpClient httpClient) => _httpClient = httpClient;
}
