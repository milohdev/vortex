using Vortex.Enums;

namespace Vortex.DTOs.Request;

public class CreateTenantRequest
{
    public string   Name             { get; set; } = "";
    public string   Slug             { get; set; } = "";
    public Currency MainCurrency     { get; set; } = Currency.COP;
    public string   ConnectionString { get; set; } = "";
}
