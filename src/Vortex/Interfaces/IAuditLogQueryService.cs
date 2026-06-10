using Vortex.DTOs.Request;
using Vortex.DTOs.Response;

namespace Vortex.Interfaces;

public interface IAuditLogQueryService
{
    Task<PagedAuditLogsResponse> GetAuditLogsAsync(GetAuditLogsRequest request, Guid tenantId);
}
