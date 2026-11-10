using UTech.Desktop.Resources;
using UTech.Domain.Reporting;

namespace UTech.Desktop.Features.Reports;

internal static class ReportingPeriodSelection
{
    public static bool TryBuild(
        ReportingPeriodKind periodKind,
        DateTime? referenceDate,
        DateTime? customFromDate,
        DateTime? customToDate,
        out ReportingDateRange period,
        out string errorMessage)
    {
        errorMessage = string.Empty;
        if (periodKind == ReportingPeriodKind.Custom)
        {
            if (customFromDate is not { } fromDate
                || customToDate is not { } toDate
                || DateOnly.FromDateTime(toDate) < DateOnly.FromDateTime(fromDate))
            {
                period = default;
                errorMessage = Strings.ReportInvalidCustomPeriod;
                return false;
            }

            period = new ReportingDateRange(
                DateOnly.FromDateTime(fromDate),
                DateOnly.FromDateTime(toDate));
            return true;
        }

        if (!Enum.IsDefined(periodKind) || referenceDate is not { } date)
        {
            period = default;
            errorMessage = Strings.ReportInvalidReferenceDate;
            return false;
        }

        period = ReportingPeriodCalculator.GetRange(
            periodKind,
            DateOnly.FromDateTime(date));
        return true;
    }
}
