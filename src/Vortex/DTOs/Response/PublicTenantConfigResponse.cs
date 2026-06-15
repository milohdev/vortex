namespace Vortex.DTOs.Response;

/// <summary>
/// Configuración operativa del tenant que cualquier usuario autenticado puede
/// consultar para mostrar comisión y tasa de cambio antes de transferir.
/// No expone datos sensibles (connection string, webhook, slug).
/// </summary>
public class PublicTenantConfigResponse
{
    public string  CommissionType      { get; set; } = "";
    public decimal CommissionValue     { get; set; }
    public decimal MaxTransactionLimit { get; set; }
    public string  MainCurrency        { get; set; } = "";
    public List<PublicExchangeRate> ExchangeRates { get; set; } = new();
}

public class PublicExchangeRate
{
    public string  From { get; set; } = "";
    public string  To   { get; set; } = "";
    public decimal Rate { get; set; }
}
