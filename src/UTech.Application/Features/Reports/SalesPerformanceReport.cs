using UTech.Domain.Reporting;

namespace UTech.Application.Features.Reports;

public sealed record SalesPerformanceReport(
    ReportingDateRange Period,
    ReportingDateRange PreviousPeriod,
    SalesPerformanceSummary Summary);
