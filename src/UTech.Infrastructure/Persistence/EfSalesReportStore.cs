using Microsoft.EntityFrameworkCore;
using UTech.Application.Abstractions;
using UTech.Domain.Reporting;

namespace UTech.Infrastructure.Persistence;

public sealed class EfSalesReportStore(UTechDbContext context) : ISalesReportStore
{
    public async Task<(SalesPeriodTotals Current, SalesPeriodTotals Previous)> GetCompletedSalesTotalsAsync(
        ReportingDateRange currentPeriod,
        ReportingDateRange previousPeriod,
        CancellationToken cancellationToken)
    {
        var totals = await context.Sales.AsNoTracking()
            .Where(sale => sale.Status == "Completed"
                && ((sale.BusinessDate >= currentPeriod.StartDate
                        && sale.BusinessDate <= currentPeriod.EndDate)
                    || (sale.BusinessDate >= previousPeriod.StartDate
                        && sale.BusinessDate <= previousPeriod.EndDate)))
            .GroupBy(sale => sale.BusinessDate >= currentPeriod.StartDate
                && sale.BusinessDate <= currentPeriod.EndDate)
            .Select(group => new
            {
                IsCurrent = group.Key,
                RevenueAr = group.Sum(sale => sale.TotalAr),
                SaleCount = group.LongCount()
            })
            .ToArrayAsync(cancellationToken);

        var current = totals.SingleOrDefault(item => item.IsCurrent);
        var previous = totals.SingleOrDefault(item => !item.IsCurrent);
        return (
            new SalesPeriodTotals(current?.RevenueAr ?? 0, current?.SaleCount ?? 0),
            new SalesPeriodTotals(previous?.RevenueAr ?? 0, previous?.SaleCount ?? 0));
    }
}
