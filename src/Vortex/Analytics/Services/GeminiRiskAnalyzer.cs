using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;

namespace Vortex.Analytics;

public record RiskScore(double Score, string Nivel, string Motivo);

public class RiskAnalyzer
{
    private readonly IHttpClientFactory    _httpFactory;
    private readonly ILogger<RiskAnalyzer> _logger;
    private readonly string                _groqApiKey;

    public RiskAnalyzer(IHttpClientFactory httpFactory, ILogger<RiskAnalyzer> logger, IConfiguration config)
    {
        _httpFactory = httpFactory;
        _logger      = logger;
        _groqApiKey  = config["Groq:ApiKey"] ?? "";
    }

    public async Task<RiskScore> AnalyzeAsync(TransactionEvent evt)
    {
        double score  = 0.0;
        string motivo = "";

        if (evt.Amount > evt.UserAvgAmount24h * 2)     { score += 0.35; motivo += "Monto inusualmente alto. "; }
        if (evt.TransactionType == "withdrawal")        { score += 0.20; motivo += "Retiro de fondos. "; }
        if (evt.HourOfDay <= 6 || evt.HourOfDay >= 22) { score += 0.25; motivo += "Horario nocturno sospechoso. "; }
        if (evt.Currency != evt.TenantMainCurrency)     { score += 0.20; motivo += "Moneda inusual para este tenant. "; }
        if (evt.UserTxCount24h > 3)                    { score += 0.20; motivo += "Alta frecuencia de transacciones. "; }
        if (evt.Amount > 1000000)                      { score += 0.25; motivo += "Monto absoluto elevado. "; }

        score = Math.Min(score, 1.0);
        if (string.IsNullOrEmpty(motivo)) motivo = "Transacción normal sin anomalías detectadas.";

        string nivel = score switch
        {
            < 0.4  => "bajo",
            < 0.75 => "moderado",
            _      => "alto"
        };

        _logger.LogInformation(
            "[Sentinel-Heurística] score={Score} nivel={Nivel} motivo={Motivo}",
            score, nivel, motivo);

        await Task.CompletedTask;
        return new RiskScore(score, nivel, motivo.Trim());
    }

    public async Task<string> GetAiExplanationAsync(TransactionEvent evt, RiskScore heuristicScore)
    {
        if (string.IsNullOrEmpty(_groqApiKey))
            return "Análisis IA no disponible.";

        try
        {
            var userMessage =
                $"Transacción: {evt.TransactionType} de {evt.Amount} {evt.Currency}. " +
                $"Promedio usuario 24h: {evt.UserAvgAmount24h}. " +
                $"Transacciones en 24h: {evt.UserTxCount24h}. " +
                $"Score de riesgo: {heuristicScore.Score:F2} ({heuristicScore.Nivel}). " +
                $"Motivo heurístico: {heuristicScore.Motivo}. " +
                $"Explica en 1-2 oraciones por qué es o no sospechosa.";

            var payload = new
            {
                model    = "llama-3.1-8b-instant",
                messages = new[]
                {
                    new
                    {
                        role    = "system",
                        content = "Eres un experto en seguridad bancaria y detección de fraude. " +
                                  "Analiza transacciones y da explicaciones concisas en español de máximo 200 caracteres."
                    },
                    new { role = "user", content = userMessage }
                },
                max_tokens  = 150,
                temperature = 0.3
            };

            var json    = JsonSerializer.Serialize(payload);
            var request = new HttpRequestMessage(HttpMethod.Post, "https://api.groq.com/openai/v1/chat/completions");
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _groqApiKey);
            request.Content = new StringContent(json, Encoding.UTF8, "application/json");

            using var http = _httpFactory.CreateClient();
            var response   = await http.SendAsync(request);
            if (!response.IsSuccessStatusCode) return "Análisis IA no disponible.";

            var body = await response.Content.ReadAsStringAsync();
            using var doc = JsonDocument.Parse(body);
            var explanation = doc.RootElement
                .GetProperty("choices")[0]
                .GetProperty("message")
                .GetProperty("content")
                .GetString();

            return string.IsNullOrWhiteSpace(explanation)
                ? "Análisis IA no disponible."
                : explanation.Trim();
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "[Sentinel] Error al llamar a Groq");
            return "Análisis IA no disponible.";
        }
    }
}
