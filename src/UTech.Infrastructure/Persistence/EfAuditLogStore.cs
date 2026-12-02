using Microsoft.EntityFrameworkCore;
using UTech.Application.Abstractions;
using UTech.Application.Features.Audit;
using UTech.Application.Time;

namespace UTech.Infrastructure.Persistence;

public sealed class EfAuditLogStore(UTechDbContext context) : IAuditLogStore
{
    public async Task<PagedAuditLogs> GetAsync(
        AuditLogQuery query,
        CancellationToken cancellationToken)
    {
        var logs = context.AuditLogs.AsNoTracking();

        if (query.FromDate is { } fromDate)
        {
            var fromUtc = BusinessClock.ToUtc(fromDate, TimeOnly.MinValue);
            logs = logs.Where(log => log.AtUtc >= fromUtc);
        }

        if (query.ToDate is { } toDate)
        {
            var toUtc = toDate == DateOnly.MaxValue
                ? DateTime.MaxValue
                : BusinessClock.ToUtc(toDate.AddDays(1), TimeOnly.MinValue);
            logs = logs.Where(log => log.AtUtc < toUtc);
        }

        if (query.UserId is { } userId)
        {
            logs = logs.Where(log => log.UserId == userId);
        }

        if (query.Action is { } action)
        {
            var pattern = $"%{action}%";
            logs = logs.Where(log => EF.Functions.Like(log.Action, pattern));
        }

        var totalCount = await logs.CountAsync(cancellationToken);
        var items = await (
            from log in logs
            join user in context.Users.AsNoTracking()
                on log.UserId equals (long?)user.Id into users
            from user in users.DefaultIfEmpty()
            orderby log.AtUtc descending, log.Id descending
            select new AuditLogItem(
                log.Id,
                log.AtUtc,
                user == null ? null : user.DisplayName,
                log.Action,
                log.EntityType,
                log.EntityId,
                log.DetailsJson))
            .Skip(query.PageIndex * query.PageSize)
            .Take(query.PageSize)
            .ToArrayAsync(cancellationToken);

        return new PagedAuditLogs(items, totalCount, query.PageIndex, query.PageSize);
    }
}
