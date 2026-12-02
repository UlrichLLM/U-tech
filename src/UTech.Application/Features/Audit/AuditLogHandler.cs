using UTech.Application.Abstractions;
using UTech.Domain.Common;
using UTech.Domain.Identity;

namespace UTech.Application.Features.Audit;

public sealed class AuditLogHandler(
    IAuditLogStore store,
    IAuthorizationService authorizationService)
{
    private const int MaximumPageSize = 100;
    private const int MaximumActionLength = 80;

    public async Task<Result<PagedAuditLogs>> ListAsync(
        AuditLogQuery query,
        CancellationToken cancellationToken)
    {
        var authorization = authorizationService.Ensure(Permission.ViewAuditLog);
        if (!authorization.IsSuccess)
        {
            return Result<PagedAuditLogs>.Failure(authorization.Error);
        }

        if (query.PageIndex < 0
            || query.PageSize is < 1 or > MaximumPageSize
            || query.PageIndex > int.MaxValue / query.PageSize
            || query.FromDate > query.ToDate
            || query.UserId is <= 0
            || query.Action?.Trim().Length > MaximumActionLength)
        {
            return Result<PagedAuditLogs>.Failure(new Error(
                "Audit.InvalidQuery",
                "Les filtres du journal d'audit sont invalides."));
        }

        var normalized = query with
        {
            Action = string.IsNullOrWhiteSpace(query.Action)
                ? null
                : query.Action.Trim()
        };

        return Result<PagedAuditLogs>.Success(
            await store.GetAsync(normalized, cancellationToken));
    }
}
