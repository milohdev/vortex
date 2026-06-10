namespace Vortex.DTOs.Response;

public class PagedAuditLogsResponse
{
    public List<AuditLogResponse> Data       { get; set; } = new();
    public int                    Page       { get; set; }
    public int                    PageSize   { get; set; }
    public long                   Total      { get; set; }
    public int                    TotalPages { get; set; }
}
