using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Vortex.Data;
using Vortex.DTOs.Response;
using Vortex.Enums;
using Vortex.Interfaces;

namespace Vortex.Services;

public class AssistantService : IAssistantService
{
    private readonly TenantDbContext          _tenantDb;
    private readonly VortexDbContext          _centralDb;
    private readonly ITenantContext           _tenantContext;
    private readonly IHttpClientFactory       _httpFactory;
    private readonly IConfiguration           _config;
    private readonly ILogger<AssistantService> _logger;

    public AssistantService(
        TenantDbContext           tenantDb,
        VortexDbContext           centralDb,
        ITenantContext            tenantContext,
        IHttpClientFactory        httpFactory,
        IConfiguration            config,
        ILogger<AssistantService> logger)
    {
        _tenantDb      = tenantDb;
        _centralDb     = centralDb;
        _tenantContext = tenantContext;
        _httpFactory   = httpFactory;
        _config        = config;
        _logger        = logger;
    }

    public async Task<AssistantChatResponse> ChatAsync(Guid userId, string message)
    {
        // 1. Usuario
        var user     = await _tenantDb.Users.FindAsync(userId);
        var userName = user != null ? $"{user.FirstName} {user.LastName}".Trim() : "Cliente";

        // 2. Cuentas activas del usuario
        var accounts = await _tenantDb.Accounts
            .Where(a => a.UserId == userId && a.Status == AccountStatus.Active)
            .OrderBy(a => a.AccountNumber)
            .ToListAsync();

        // 3. Últimas 10 transacciones en cualquiera de sus cuentas
        var accountIds = accounts.Select(a => (Guid?)a.Id).ToHashSet();
        var recentTxs  = await _tenantDb.Transactions
            .Where(t => accountIds.Contains(t.SourceAccountId) ||
                        accountIds.Contains(t.DestAccountId))
            .OrderByDescending(t => t.CreatedAt)
            .Take(10)
            .ToListAsync();

        // 4. Nombre del tenant desde bankos_central
        var tenant     = await _centralDb.Tenants.FirstOrDefaultAsync(t => t.Id == _tenantContext.TenantId);
        var tenantName = tenant?.Name ?? _tenantContext.TenantSlug;

        // 5. Construir contexto financiero real
        var accountsInfo = accounts.Count > 0
            ? string.Join("\n", accounts.Select(a =>
                $"- Cuenta {a.AccountNumber} ({a.Currency}): Saldo ${a.Balance:N2}"))
            : "- Sin cuentas activas";

        var txInfo = recentTxs.Count > 0
            ? string.Join("\n", recentTxs.Select(t =>
                $"- {t.Type} {t.OriginalAmount:N2} {t.OriginalCurrency} ({t.CreatedAt:dd/MM/yyyy})"))
            : "- Sin transacciones recientes";

        var systemContext = $"""
            Eres un asistente bancario virtual de {tenantName}.
            Responde SIEMPRE en español, de forma amigable y concisa (máximo 150 palabras).
            NO inventes datos — usa SOLO la información proporcionada.

            INFORMACIÓN DEL CLIENTE:
            - Nombre: {userName}
            - Tenant: {tenantName}

            CUENTAS ACTIVAS:
            {accountsInfo}

            ÚLTIMAS TRANSACCIONES:
            {txInfo}
            """;

        var reply = await CallGroqAsync(systemContext, message);
        return new AssistantChatResponse { Reply = reply };
    }

    private async Task<string> CallGroqAsync(string systemContext, string userMessage)
    {
        const string Fallback = "Lo siento, el asistente no está disponible en este momento. Intenta más tarde.";

        var apiKey = _config["Groq:ApiKey"] ?? "";
        if (string.IsNullOrEmpty(apiKey)) return Fallback;

        try
        {
            var payload = new
            {
                model    = "llama-3.1-8b-instant",
                messages = new[]
                {
                    new { role = "system", content = systemContext },
                    new { role = "user",   content = userMessage  }
                },
                max_tokens  = 200,
                temperature = 0.5
            };

            var json    = JsonSerializer.Serialize(payload);
            var request = new HttpRequestMessage(HttpMethod.Post, "https://api.groq.com/openai/v1/chat/completions");
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", apiKey);
            request.Content = new StringContent(json, Encoding.UTF8, "application/json");

            using var http = _httpFactory.CreateClient();
            var response   = await http.SendAsync(request);
            if (!response.IsSuccessStatusCode) return Fallback;

            var body = await response.Content.ReadAsStringAsync();
            using var doc = JsonDocument.Parse(body);
            var reply = doc.RootElement
                .GetProperty("choices")[0]
                .GetProperty("message")
                .GetProperty("content")
                .GetString();

            return string.IsNullOrWhiteSpace(reply) ? Fallback : reply.Trim();
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "[Assistant] Error al llamar a Groq");
            return Fallback;
        }
    }
}
