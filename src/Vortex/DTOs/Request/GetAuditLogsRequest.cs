namespace Vortex.DTOs.Request;

public class GetAuditLogsRequest
{
    public int     Page       { get; set; } = 1;
    public int     PageSize   { get; set; } = 20;
    public string? Action     { get; set; }
    public string? EntityType { get; set; }
}
