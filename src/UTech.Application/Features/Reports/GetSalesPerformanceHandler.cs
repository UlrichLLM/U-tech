using UTech.Application.Abstractions;
using UTech.Domain.Common;
using UTech.Domain.Identity;
using UTech.Domain.Reporting;

namespace UTech.Application.Features.Reports;

public sealed class GetSalesPerformanceHandler(
    ISalesReportStore store,
    IAuthorizationService authorizationService)
{
    public async Task<Result<SalesPerformanceReport>> ExecuteAsync(
        ReportingDateRange period,
        CancellationToken cancellationToken)
    {
        var authorization = authorizationService.Ensure(Permission.ViewSalesHistory);
        if (!authorization.IsSuccess)
        {
            return Result<SalesPerformanceReport>.Failure(authorization.Error);
        }

        if (period.EndDate < period.StartDate)
        {
            return Result<SalesPerformanceReport>.Failure(new Error(
                "Reports.Period.Invalid",
                "La période du rapport est invalide."));
        }

        var periodLength = period.EndDate.DayNumber - period.StartDate.DayNumber + 1;
        if (period.StartDate.DayNumber < periodLength)
        {
            return Result<SalesPerformanceReport>.Failure(new Error(
                "Reports.Period.PreviousOutOfRange",
                "La période précédente ne peut pas être représentée."));
        }

        var previousPeriod = new ReportingDateRange(
            DateOnly.FromDayNumber(period.StartDate.DayNumber - periodLength),
            DateOnly.FromDayNumber(period.StartDate.DayNumber - 1));
        var totals = await store.GetCompletedSalesTotalsAsync(
            period,
            previousPeriod,
            cancellationToken);
        var summary = SalesPerformanceCalculator.Calculate(totals.Current, totals.Previous);

        return Result<SalesPerformanceReport>.Success(
            new SalesPerformanceReport(period, previousPeriod, summary));
    }
}
