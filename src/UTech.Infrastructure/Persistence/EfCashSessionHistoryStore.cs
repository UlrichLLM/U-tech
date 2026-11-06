using Microsoft.EntityFrameworkCore;
using UTech.Application.Abstractions;
using UTech.Application.Features.Cash;

namespace UTech.Infrastructure.Persistence;

public sealed class EfCashSessionHistoryStore(UTechDbContext context) : ICashSessionHistoryStore
{
    public async Task<PagedCashSessionHistory> GetHistoryAsync(
        CashSessionHistoryQuery query,
        CancellationToken cancellationToken)
    {
        var sessions = context.CashSessions.AsNoTracking();
        if (query.FromDate is { } fromDate)
        {
            sessions = sessions.Where(session => session.BusinessDate >= fromDate);
        }

        if (query.ToDate is { } toDate)
        {
            sessions = sessions.Where(session => session.BusinessDate <= toDate);
        }

        if (query.OpenedByUserId is { } openedByUserId)
        {
            sessions = sessions.Where(session => session.OpenedByUserId == openedByUserId);
        }

        var totalCount = await sessions.CountAsync(cancellationToken);
        var page = await (
            from session in sessions
            join seller in context.Users.AsNoTracking()
                on session.OpenedByUserId equals seller.Id
            join remittance in context.CashRemittances.AsNoTracking()
                on session.Id equals remittance.CashSessionId into remittances
            from remittance in remittances.DefaultIfEmpty()
            join confirmer in context.Users.AsNoTracking()
                on (remittance == null ? null : remittance.ConfirmedByUserId) equals (long?)confirmer.Id
                into confirmers
            from confirmer in confirmers.DefaultIfEmpty()
            orderby session.BusinessDate descending, session.OpenedAtUtc descending, session.Id descending
            select new
            {
                Session = session,
                SellerName = seller.DisplayName,
                Remittance = remittance,
                ConfirmerName = confirmer == null ? null : confirmer.DisplayName
            })
            .Skip(query.PageIndex * query.PageSize)
            .Take(query.PageSize)
            .Select(item => new CashSessionHistoryItem(
                item.Session.Id,
                item.Session.BusinessDate,
                item.Session.OpenedAtUtc,
                item.SellerName,
                item.Session.OpeningFloatAr,
                item.Session.Status == "Open",
                item.Session.ClosedAtUtc,
                item.Session.CashExpectedAr,
                item.Session.CashCountedAr,
                item.Session.VarianceAr,
                item.Session.VarianceReason,
                item.Session.FloatLeftAr,
                item.Remittance == null ? null : item.Remittance.AmountAr,
                item.Remittance == null ? null : item.Remittance.ConfirmedAtUtc,
                item.ConfirmerName))
            .ToArrayAsync(cancellationToken);

        return new PagedCashSessionHistory(page, totalCount, query.PageIndex, query.PageSize);
    }
}
