using Shouldly;
using UTech.Application.Abstractions;
using UTech.Application.Authorization;
using UTech.Application.Features.Reports;
using UTech.Domain.Identity;
using UTech.Domain.Reporting;

namespace UTech.Application.Tests.Reports;

public sealed class GetSalesPerformanceHandlerTests
{
    [Fact]
    public async Task Execute_SellerIsRefusedBeforeStoreRead()
    {
        var store = new RecordingSalesReportStore();
        var handler = CreateHandler(store, Role.Seller);

        var result = await handler.ExecuteAsync(
            new ReportingDateRange(new DateOnly(2026, 11, 5), new DateOnly(2026, 11, 6)),
            TestContext.Current.CancellationToken);

        result.IsSuccess.ShouldBeFalse();
        result.Error.Code.ShouldBe("Auth.Forbidden");
        store.ReadCount.ShouldBe(0);
    }

    [Fact]
    public async Task Execute_OwnerGetsPreviousEqualLengthPeriodAndPerformanceSummary()
    {
        var store = new RecordingSalesReportStore(
            new SalesPeriodTotals(110_000, 3),
            new SalesPeriodTotals(100_000, 2));
        var handler = CreateHandler(store, Role.Owner);
        var period = new ReportingDateRange(
            new DateOnly(2026, 11, 5),
            new DateOnly(2026, 11, 6));

        var result = await handler.ExecuteAsync(period, TestContext.Current.CancellationToken);

        result.IsSuccess.ShouldBeTrue();
        store.ReadCount.ShouldBe(1);
        result.Value.Period.ShouldBe(period);
        result.Value.PreviousPeriod.ShouldBe(new ReportingDateRange(
            new DateOnly(2026, 11, 3),
            new DateOnly(2026, 11, 4)));
        result.Value.Summary.RevenueAr.ShouldBe(110_000);
        result.Value.Summary.PreviousRevenueAr.ShouldBe(100_000);
        result.Value.Summary.RevenueChangeAr.ShouldBe(10_000);
        result.Value.Summary.RevenueChangePercent.ShouldBe(10m);
        result.Value.Summary.AverageBasketAr.ShouldBe(36_667);
    }

    [Fact]
    public async Task Execute_PeriodAtMinimumDateReturnsErrorWithoutStoreRead()
    {
        var store = new RecordingSalesReportStore();
        var handler = CreateHandler(store, Role.Owner);

        var result = await handler.ExecuteAsync(
            new ReportingDateRange(DateOnly.MinValue, DateOnly.MinValue),
            TestContext.Current.CancellationToken);

        result.IsSuccess.ShouldBeFalse();
        result.Error.Code.ShouldBe("Reports.Period.PreviousOutOfRange");
        store.ReadCount.ShouldBe(0);
    }

    [Fact]
    public async Task Execute_WhenPeriodIsDefaultValueCannotBuildPreviousPeriod()
    {
        var store = new RecordingSalesReportStore();
        var handler = CreateHandler(store, Role.Owner);

        var result = await handler.ExecuteAsync(
            default,
            TestContext.Current.CancellationToken);

        result.IsSuccess.ShouldBeFalse();
        result.Error.Code.ShouldBe("Reports.Period.PreviousOutOfRange");
        store.ReadCount.ShouldBe(0);
    }

    private static GetSalesPerformanceHandler CreateHandler(
        RecordingSalesReportStore store,
        Role role)
    {
        var user = new TestCurrentUser(role);
        return new GetSalesPerformanceHandler(store, new AuthorizationService(user));
    }

    private sealed class RecordingSalesReportStore(
        SalesPeriodTotals? current = null,
        SalesPeriodTotals? previous = null) : ISalesReportStore
    {
        public int ReadCount { get; private set; }

        public ReportingDateRange? CurrentPeriod { get; private set; }

        public ReportingDateRange? PreviousPeriod { get; private set; }

        public Task<(SalesPeriodTotals Current, SalesPeriodTotals Previous)> GetCompletedSalesTotalsAsync(
            ReportingDateRange currentPeriod,
            ReportingDateRange previousPeriod,
            CancellationToken cancellationToken)
        {
            ReadCount++;
            CurrentPeriod = currentPeriod;
            PreviousPeriod = previousPeriod;
            return Task.FromResult((
                current ?? new SalesPeriodTotals(0, 0),
                previous ?? new SalesPeriodTotals(0, 0)));
        }

        public Task<IReadOnlyList<SalesReportCategory>> GetSalesReportCategoriesAsync(
            CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<SalesReportCategory>>([]);

        public Task<IReadOnlyList<TopSellingProduct>> GetTopSellingProductsAsync(
            TopSellingProductsQuery query,
            CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<TopSellingProduct>>([]);

        public Task<SalesAnalysisReport> GetSalesAnalysisAsync(
            SalesAnalysisQuery query,
            CancellationToken cancellationToken) =>
            Task.FromResult(new SalesAnalysisReport(
                [],
                [],
                [],
                new GrossMarginSummary(0, 0, 0, 0, 0),
                []));
    }

    private sealed class TestCurrentUser(Role role) : ICurrentUser
    {
        public long Id => 42;

        public Role Role { get; } = role;

        public bool MustChangePassword => false;
    }
}
