using UTech.Domain.Reporting;

namespace UTech.Application.Abstractions;

public interface ISalesReportStore
{
    public Task<(SalesPeriodTotals Current, SalesPeriodTotals Previous)> GetCompletedSalesTotalsAsync(
        ReportingDateRange currentPeriod,
        ReportingDateRange previousPeriod,
        CancellationToken cancellationToken);
}
