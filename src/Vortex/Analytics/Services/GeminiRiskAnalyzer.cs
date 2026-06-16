using System.Text;
using System.Text.Json;

namespace Vortex.Analytics;

public record RiskScore(double Score, string Nivel, string Motivo);

public class GeminiRiskAnalyzer
{
    private readonly IHttpClientFactory          _httpFactory;
    private readonly string                      _apiKey;
    private readonly ILogger<GeminiRiskAnalyzer> _logger;

    public GeminiRiskAnalyzer(IHttpClientFactory httpFactory, IConfiguration config, ILogger<GeminiRiskAnalyzer> logger)
    {
        _httpFactory = httpFactory;
        _apiKey      = config["Gemini:ApiKey"] ?? "";
        _logger      = logger;
    }

    public async Task<RiskScore> AnalyzeAsync(TransactionEvent evt)
    {
        if (string.IsNullOrEmpty(_apiKey))
            return new RiskScore(0.0, "bajo", "Análisis no disponible");

        try
        {
            var prompt = BuildPrompt(evt);
            var requestBody = new
            {
                contents = new[]
                {
                    new { parts = new[] { new { text = prompt } } }
                }
            };

            var json    = JsonSerializer.Serialize(requestBody);
            var content = new StringContent(json, Encoding.UTF8, "application/json");
            var url     = $"https://generativelanguage.googleapis.com/v1beta/models/gemini-2.0-flash:generateContent?key={_apiKey}";

            _logger.LogWarning("[Gemini] Enviando request para transacción {Id}", evt.TransactionId);

            using var http     = _httpFactory.CreateClient();
            var       response = await http.PostAsync(url, content);

            _logger.LogWarning("[Gemini] HTTP Status: {Status}", response.StatusCode);

            var body = await response.Content.ReadAsStringAsync();
            _logger.LogWarning("[Gemini] Raw body: {Body}", body);

            if (!response.IsSuccessStatusCode)
                return new RiskScore(0.0, "bajo", "Error HTTP Gemini");

            if (string.IsNullOrWhiteSpace(body))
                return new RiskScore(0.0, "bajo", "Body vacío de Gemini");

            return ParseGeminiResponse(body);
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[Sentinel] Gemini error: {ex.Message}");
            return new RiskScore(0.0, "bajo", "Error de análisis");
        }
    }

    private static string BuildPrompt(TransactionEvent evt) => $$"""
        Eres un sistema experto en detección de fraude bancario.
        Analiza esta transacción y devuelve ÚNICAMENTE un JSON válido.

        TRANSACCIÓN:
        - Tipo: {{evt.TransactionType}}
        - Monto: {{evt.Amount}} {{evt.Currency}}
        - Moneda principal del banco: {{evt.TenantMainCurrency}}
        - Hora del día: {{evt.HourOfDay}}:00

        HISTORIAL DEL USUARIO (últimas 24h):
        - Cantidad de transacciones: {{evt.UserTxCount24h}}
        - Monto promedio: {{evt.UserAvgAmount24h}} {{evt.TenantMainCurrency}}
        - Monedas usadas: {{evt.UserCurrencies24h}}

        REGLAS DE RIESGO:
        1. Monto > 10x el promedio del usuario → riesgo alto
        2. Moneda diferente a la habitual del usuario → riesgo moderado
        3. Hora entre 0:00 y 5:00 AM → riesgo moderado
        4. Retiro > 50% del promedio diario → riesgo elevado
        5. Más de 10 transacciones en 24h → posible automatización

        Responde SOLO con este JSON (sin markdown, sin explicación):
        {"score": 0.0, "nivel": "bajo", "motivo": "..."}

        Donde:
        - score: número entre 0.0 y 1.0
        - nivel: "bajo" (0-0.4), "moderado" (0.4-0.75), "alto" (>0.75)
        - motivo: explicación breve en español de máximo 100 caracteres
        """;

    private static RiskScore ParseGeminiResponse(string body)
    {
        try
        {
            using var doc = JsonDocument.Parse(body);
            var text = doc
                .RootElement
                .GetProperty("candidates")[0]
                .GetProperty("content")
                .GetProperty("parts")[0]
                .GetProperty("text")
                .GetString() ?? "";

            // Strip possible markdown fences
            text = text.Trim();
            if (text.StartsWith("```"))
            {
                var lines = text.Split('\n');
                text = string.Join('\n', lines[1..]);
            }
            if (text.TrimEnd().EndsWith("```"))
                text = text[..text.LastIndexOf("```")];

            // Isolate the JSON object
            var start = text.IndexOf('{');
            var end   = text.LastIndexOf('}');
            if (start >= 0 && end > start)
                text = text[start..(end + 1)];

            var opts   = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
            var result = JsonSerializer.Deserialize<RiskScoreDto>(text, opts);
            return result is null
                ? new RiskScore(0.0, "bajo", "Error de análisis")
                : new RiskScore(result.Score, result.Nivel ?? "bajo", result.Motivo ?? "Sin motivo");
        }
        catch
        {
            return new RiskScore(0.0, "bajo", "Error de análisis");
        }
    }

    // Internal DTO — only used for JSON deserialization of Gemini's response
    private sealed record RiskScoreDto(double Score, string? Nivel, string? Motivo);
}
