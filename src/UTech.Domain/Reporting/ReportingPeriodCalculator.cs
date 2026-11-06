namespace UTech.Domain.Reporting;

public enum ReportingPeriodKind
{
    Day,
    IsoWeek,
    Month,
    Year,
    Custom
}

public readonly record struct ReportingDateRange
{
    public DateOnly StartDate { get; }
    public DateOnly EndDate { get; }

    public ReportingDateRange(DateOnly startDate, DateOnly endDate)
    {
        if (endDate < startDate)
        {
            throw new ArgumentException("The end date must not precede the start date.", nameof(endDate));
        }

        StartDate = startDate;
        EndDate = endDate;
    }
}

public static class ReportingPeriodCalculator
{
    public static ReportingDateRange GetRange(
        ReportingPeriodKind kind,
        DateOnly referenceDate,
        DateOnly? customStartDate = null,
        DateOnly? customEndDate = null)
    {
        if (kind == ReportingPeriodKind.Custom)
        {
            if (customStartDate is null || customEndDate is null)
            {
                throw new ArgumentException("Custom periods require both boundary dates.", nameof(customStartDate));
            }

            return new ReportingDateRange(customStartDate.Value, customEndDate.Value);
        }

        if (customStartDate is not null || customEndDate is not null)
        {
            throw new ArgumentException("Boundary dates are only valid for a custom period.", nameof(customStartDate));
        }

        return kind switch
        {
            ReportingPeriodKind.Day => new ReportingDateRange(referenceDate, referenceDate),
            ReportingPeriodKind.IsoWeek => GetIsoWeek(referenceDate),
            ReportingPeriodKind.Month => GetMonth(referenceDate),
            ReportingPeriodKind.Year => GetYear(referenceDate),
            _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, "Unknown reporting period.")
        };
    }

    private static ReportingDateRange GetIsoWeek(DateOnly date)
    {
        var daysSinceMonday = ((int)date.DayOfWeek + 6) % 7;
        var startDate = date.AddDays(-daysSinceMonday);
        return new ReportingDateRange(startDate, startDate.AddDays(6));
    }

    private static ReportingDateRange GetMonth(DateOnly date)
        => new(
            new DateOnly(date.Year, date.Month, 1),
            new DateOnly(date.Year, date.Month, DateTime.DaysInMonth(date.Year, date.Month)));

    private static ReportingDateRange GetYear(DateOnly date)
        => new(new DateOnly(date.Year, 1, 1), new DateOnly(date.Year, 12, 31));
}
