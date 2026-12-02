using UTech.Application.Features.Audit;

namespace UTech.Application.Abstractions;

public interface IAuditLogStore
{
    public Task<PagedAuditLogs> GetAsync(AuditLogQuery query, CancellationToken cancellationToken);
}
