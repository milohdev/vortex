using System.Text;
using System.Text.Json;
using MongoDB.Bson;
using MongoDB.Driver;
using Vortex.Interfaces;

namespace Vortex.Analytics;

public class SentinelBackgroundService : BackgroundService
{
    private readonly RiskAnalyzer                      _analyzer;
    private readonly IMongoDatabase                    _mongo;
    private readonly IDiscordNotificationService       _discord;
    private readonly ILogger<SentinelBackgroundService> _logger;
    private readonly IConfiguration                    _config;

    public SentinelBackgroundService(
        RiskAnalyzer                        analyzer,
        IMongoDatabase                      mongo,
        IDiscordNotificationService         discord,
        ILogger<SentinelBackgroundService>  logger,
        IConfiguration                      config)
    {
        _analyzer = analyzer;
        _mongo    = mongo;
        _discord  = discord;
        _logger   = logger;
        _config   = config;
    }

    protected override async Task ExecuteAsync(CancellationToken ct)
    {
        await foreach (var evt in SentinelChannel.Reader.ReadAllAsync(ct))
        {
            try   { await ProcessAsync(evt, ct); }
            catch (Exception ex)
            {
                _logger.LogError(ex, "[Sentinel] Error procesando {Id}", evt.TransactionId);
            }
        }
    }

    private async Task ProcessAsync(TransactionEvent evt, CancellationToken ct)
    {
        // 1. Score heurístico (síncrono, instantáneo)
        var risk = await _analyzer.AnalyzeAsync(evt);

        // 2. Explicación IA con Groq sólo si el score supera el umbral
        string aiExplanation = "Transacción dentro de parámetros normales.";
        if (risk.Score > 0.40)
            aiExplanation = await _analyzer.GetAiExplanationAsync(evt, risk);

        // 3. Guardar en MongoDB con ambos análisis
        var doc = new BsonDocument
        {
            ["transaction_id"]    = evt.TransactionId.ToString(),
            ["tenant_slug"]       = evt.TenantSlug,
            ["account_number"]    = evt.AccountNumber,
            ["amount"]            = (double)evt.Amount,
            ["currency"]          = evt.Currency,
            ["heuristic_score"]   = risk.Score,
            ["nivel"]             = risk.Nivel,
            ["heuristic_motivo"]  = risk.Motivo,
            ["ai_explanation"]    = aiExplanation,
            ["hora"]              = evt.HourOfDay,
            ["created_at"]        = evt.CreatedAt
        };
        await _mongo.GetCollection<BsonDocument>("sentinel_alerts")
            .InsertOneAsync(doc, cancellationToken: ct);

        // 4. Si score > 0.60 → editar embed de Discord con ambos análisis
        if (risk.Score > 0.60 && !string.IsNullOrEmpty(evt.WebhookMessageId))
            await EditDiscordEmbedAsync(evt, risk, aiExplanation);

        _logger.LogInformation(
            "[Sentinel] {Id} → score={Score} nivel={Nivel} ai={Ai}",
            evt.TransactionId, risk.Score, risk.Nivel, aiExplanation);
    }

    private async Task EditDiscordEmbedAsync(TransactionEvent evt, RiskScore risk, string aiExplanation)
    {
        var webhookUrl = _config["Discord:WebhookUrl"] ?? "";
        if (string.IsNullOrEmpty(webhookUrl)) return;

        var parts = webhookUrl.Replace("https://discord.com/api/webhooks/", "").Split('/');
        if (parts.Length < 2) return;

        var patchUrl = $"https://discord.com/api/webhooks/{parts[0]}/{parts[1]}" +
                       $"/messages/{evt.WebhookMessageId}";

        var alertEmbed = new
        {
            embeds = new[]
            {
                new
                {
                    title       = "🚨 ALERTA DE SEGURIDAD DETECTADA",
                    description = $"**Score de Riesgo: {risk.Score:P0}**",
                    color       = 0xFF0000,
                    fields      = new object[]
                    {
                        new { name = "📊 Análisis Heurístico",    value = risk.Motivo,    inline = false },
                        new { name = "🤖 Análisis IA (Llama 3.1)", value = aiExplanation, inline = false },
                        new { name = "Cuenta", value = evt.AccountNumber,                inline = true  },
                        new { name = "Monto",  value = $"{evt.Amount:N2} {evt.Currency}", inline = true  },
                        new { name = "Nivel",  value = risk.Nivel.ToUpper(),             inline = true  }
                    },
                    footer = new { text = "⚡ Vortex Sentinel AI — Heurística + Llama 3.1" }
                }
            }
        };

        try
        {
            var json    = JsonSerializer.Serialize(alertEmbed);
            var content = new StringContent(json, Encoding.UTF8, "application/json");
            using var http = new HttpClient();
            await http.PatchAsync(patchUrl, content);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "[Sentinel] No se pudo editar embed Discord para msg={MsgId}", evt.WebhookMessageId);
        }
    }
}
