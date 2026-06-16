namespace Vortex.Analytics;

public record RiskScore(double Score, string Nivel, string Motivo);

public class GeminiRiskAnalyzer
{
    private readonly ILogger<GeminiRiskAnalyzer> _logger;

    public GeminiRiskAnalyzer(ILogger<GeminiRiskAnalyzer> logger)
    {
        _logger = logger;
    }

    public async Task<RiskScore> AnalyzeAsync(TransactionEvent evt)
    {
        double score  = 0.0;
        string motivo = "";

        if (evt.Amount > evt.UserAvgAmount24h * 2)
        {
            score  += 0.35;
            motivo += "Monto inusualmente alto. ";
        }

        if (evt.TransactionType == "withdrawal")
        {
            score  += 0.20;
            motivo += "Retiro de fondos. ";
        }

        if (evt.HourOfDay <= 6 || evt.HourOfDay >= 22)
        {
            score  += 0.25;
            motivo += "Horario nocturno sospechoso. ";
        }

        if (evt.Currency != evt.TenantMainCurrency)
        {
            score  += 0.20;
            motivo += "Moneda inusual para este tenant. ";
        }

        if (evt.UserTxCount24h > 3)
        {
            score  += 0.20;
            motivo += "Alta frecuencia de transacciones. ";
        }

        if (evt.Amount > 1000000)
        {
            score  += 0.25;
            motivo += "Monto absoluto elevado. ";
        }

        score = Math.Min(score, 1.0);

        if (string.IsNullOrEmpty(motivo))
            motivo = "Transacción normal sin anomalías detectadas.";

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
}
