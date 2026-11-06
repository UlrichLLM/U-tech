namespace UTech.Domain.Reporting;

public sealed record SalesPeriodTotals(long RevenueAr, long SaleCount);

public sealed record SalesPerformanceSummary(
    long RevenueAr,
    long SaleCount,
    long AverageBasketAr,
    long PreviousRevenueAr,
    long RevenueChangeAr,
    decimal? RevenueChangePercent);

public static class SalesPerformanceCalculator
{
    public static SalesPerformanceSummary Calculate(
        SalesPeriodTotals current,
        SalesPeriodTotals previous)
    {
        Validate(current, nameof(current));
        Validate(previous, nameof(previous));

        var averageBasketAr = current.SaleCount == 0
            ? 0
            : checked((long)(((Int128)current.RevenueAr + current.SaleCount / 2) / current.SaleCount));
        var revenueChangeAr = checked(current.RevenueAr - previous.RevenueAr);
        decimal? revenueChangePercent = previous.RevenueAr == 0
            ? null
            : decimal.Round(
                (decimal)revenueChangeAr / previous.RevenueAr * 100,
                2,
                MidpointRounding.AwayFromZero);

        return new SalesPerformanceSummary(
            current.RevenueAr,
            current.SaleCount,
            averageBasketAr,
            previous.RevenueAr,
            revenueChangeAr,
            revenueChangePercent);
    }

    private static void Validate(SalesPeriodTotals totals, string parameterName)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(totals.RevenueAr, parameterName);
        ArgumentOutOfRangeException.ThrowIfNegative(totals.SaleCount, parameterName);

        if (totals.SaleCount == 0 && totals.RevenueAr != 0)
        {
            throw new ArgumentException("A period without completed sales must have zero revenue.", parameterName);
        }
    }
}
