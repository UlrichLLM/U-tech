namespace UTech.Application.Features.Audit;

public sealed record AuditLogQuery(
    DateOnly? FromDate,
    DateOnly? ToDate,
    long? UserId,
    string? Action,
    int PageIndex,
    int PageSize);

public sealed record AuditLogItem(
    long Id,
    DateTime AtUtc,
    string? UserName,
    string Action,
    string EntityType,
    long? EntityId,
    string? DetailsJson);

public sealed record PagedAuditLogs(
    IReadOnlyList<AuditLogItem> Items,
    int TotalCount,
    int PageIndex,
    int PageSize);
