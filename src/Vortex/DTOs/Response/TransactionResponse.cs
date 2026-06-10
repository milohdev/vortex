using Vortex.Enums;

namespace Vortex.DTOs.Response;

public class TransactionResponse
{
    public Guid         Id               { get; set; }
    public string       Type             { get; set; } = "";
    public decimal      OriginalAmount   { get; set; }
    public CurrencyType OriginalCurrency { get; set; }
    public decimal?     ConvertedAmount  { get; set; }
    public CurrencyType DestCurrency     { get; set; }
    public decimal?     ExchangeRate     { get; set; }
    public decimal      Commission       { get; set; }
    public string       Status           { get; set; } = "";
    public string?      Description      { get; set; }
    public DateTime     CreatedAt        { get; set; }
}
