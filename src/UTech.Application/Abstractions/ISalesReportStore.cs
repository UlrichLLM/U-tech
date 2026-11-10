using UTech.Application.Features.Reports;
using UTech.Domain.Reporting;

namespace UTech.Application.Abstractions;

public interface ISalesReportStore
{
    public Task<(SalesPeriodTotals Current, SalesPeriodTotals Previous)> GetCompletedSalesTotalsAsync(
        ReportingDateRange currentPeriod,
        ReportingDateRange previousPeriod,
        CancellationToken cancellationToken);

    public Task<IReadOnlyList<SalesReportCategory>> GetSalesReportCategoriesAsync(
        CancellationToken cancellationToken);

    public Task<IReadOnlyList<TopSellingProduct>> GetTopSellingProductsAsync(
        TopSellingProductsQuery query,
        CancellationToken cancellationToken);

    public Task<SalesAnalysisReport> GetSalesAnalysisAsync(
        SalesAnalysisQuery query,
        CancellationToken cancellationToken);
}
