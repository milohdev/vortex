namespace Vortex.DTOs.Response.Platform;

public class TenantListResponse
{
    public Guid     Id           { get; set; }
    public string   Name         { get; set; } = string.Empty;
    public string   Slug         { get; set; } = string.Empty;
    public string   MainCurrency { get; set; } = string.Empty;
    public bool     IsActive     { get; set; }
    public DateTime CreatedAt    { get; set; }
}
