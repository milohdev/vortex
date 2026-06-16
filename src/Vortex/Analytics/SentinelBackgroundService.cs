using System.Text;
using System.Text.Json;
using MongoDB.Bson;
using MongoDB.Driver;
using Vortex.Interfaces;

namespace Vortex.Analytics;

public class SentinelBackgroundService : BackgroundService
{
    private readonly GeminiRiskAnalyzer               _gemini;
    private readonly IMongoDatabase                   _mongo;
    private readonly IDiscordNotificationService      _discord;
    private readonly ILogger<SentinelBackgroundService> _logger;
    private readonly IConfiguration                   _config;

    public SentinelBackgroundService(
        GeminiRiskAnalyzer                 gemini,
        IMongoDatabase                     mongo,
        IDiscordNotificationService        discord,
        ILogger<SentinelBackgroundService> logger,
        IConfiguration                     config)
    {
        _gemini  = gemini;
        _mongo   = mongo;
        _discord = discord;
        _logger  = logger;
        _config  = config;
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
        // 1. Analizar con Gemini
        var risk = await _gemini.AnalyzeAsync(evt);

        // 2. Guardar en MongoDB colección "sentinel_alerts"
        var doc = new BsonDocument
        {
            ["transaction_id"] = evt.TransactionId.ToString(),
            ["tenant_slug"]    = evt.TenantSlug,
            ["account_number"] = evt.AccountNumber,
            ["amount"]         = (double)evt.Amount,
            ["currency"]       = evt.Currency,
            ["score"]          = risk.Score,
            ["nivel"]          = risk.Nivel,
            ["motivo"]         = risk.Motivo,
            ["hora"]           = evt.HourOfDay,
            ["created_at"]     = evt.CreatedAt
        };
        await _mongo.GetCollection<BsonDocument>("sentinel_alerts")
            .InsertOneAsync(doc, cancellationToken: ct);

        // 3. Si score > 0.75 → editar embed de Discord con alerta roja
        if (risk.Score > 0.75 && !string.IsNullOrEmpty(evt.WebhookMessageId))
            await EditDiscordEmbedAsync(evt, risk);

        _logger.LogInformation(
            "[Sentinel] {Id} → score={Score} nivel={Nivel} motivo={Motivo}",
            evt.TransactionId, risk.Score, risk.Nivel, risk.Motivo);
    }

    private async Task EditDiscordEmbedAsync(TransactionEvent evt, RiskScore risk)
    {
        var webhookUrl = _config["Discord:WebhookUrl"] ?? "";
        if (string.IsNullOrEmpty(webhookUrl)) return;

        // Parse id and token from https://discord.com/api/webhooks/{id}/{token}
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
                    title       = "🚨 ALERTA DE SEGURIDAD DETECTADA POR IA",
                    description = $"Score de riesgo: **{risk.Score:P0}**\nMotivo: {risk.Motivo}",
                    color       = 0xFF0000,
                    fields      = new[]
                    {
                        new { name = "Cuenta", value = evt.AccountNumber,              inline = true },
                        new { name = "Monto",  value = $"{evt.Amount:N2} {evt.Currency}", inline = true },
                        new { name = "Nivel",  value = risk.Nivel.ToUpper(),           inline = true }
                    },
                    footer = new { text = "⚡ Vortex Sentinel AI" }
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
