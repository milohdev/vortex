using AutoMapper;
using MongoDB.Driver;
using Vortex.DTOs.Request;
using Vortex.DTOs.Response;
using Vortex.Interfaces;
using Vortex.Models;

namespace Vortex.Services;

public class AuditLogQueryService : IAuditLogQueryService
{
    private readonly IMongoCollection<AuditLog> _collection;
    private readonly IMapper                    _mapper;

    public AuditLogQueryService(IMongoDatabase database, IMapper mapper)
    {
        _collection = database.GetCollection<AuditLog>("audit_logs");
        _mapper     = mapper;
    }

    public async Task<PagedAuditLogsResponse> GetAuditLogsAsync(
        GetAuditLogsRequest request, Guid tenantId)
    {
        var filter = Builders<AuditLog>.Filter.Eq(x => x.TenantId, tenantId);

        if (request.Action is not null)
            filter &= Builders<AuditLog>.Filter.Eq(x => x.Action, request.Action);

        if (request.EntityType is not null)
            filter &= Builders<AuditLog>.Filter.Eq(x => x.EntityType, request.EntityType);

        var total    = await _collection.CountDocumentsAsync(filter);
        var pageSize = Math.Min(request.PageSize, 100);

        var items = await _collection
            .Find(filter)
            .SortByDescending(x => x.CreatedAt)
            .Skip((request.Page - 1) * pageSize)
            .Limit(pageSize)
            .ToListAsync();

        return new PagedAuditLogsResponse
        {
            Data       = _mapper.Map<List<AuditLogResponse>>(items),
            Page       = request.Page,
            PageSize   = pageSize,
            Total      = total,
            TotalPages = (int)Math.Ceiling((double)total / pageSize)
        };
    }
}
