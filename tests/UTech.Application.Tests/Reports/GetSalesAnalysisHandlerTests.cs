using Shouldly;
using UTech.Application.Abstractions;
using UTech.Application.Authorization;
using UTech.Application.Features.Reports;
using UTech.Domain.Identity;
using UTech.Domain.Reporting;

namespace UTech.Application.Tests.Reports;

public sealed class GetSalesAnalysisHandlerTests
{
    [Fact]
    public async Task Execute_OwnerLoadsAnalysisForPeriodAndDeadStockThreshold()
    {
        var store = new RecordingSalesReportStore();
        var handler = CreateHandler(store, Role.Owner);
        var query = new SalesAnalysisQuery(
            new ReportingDateRange(new DateOnly(2026, 11, 1), new DateOnly(2026, 11, 30)),
            new DateOnly(2026, 11, 30),
            90);

        var result = await handler.ExecuteAsync(query, TestContext.Current.CancellationToken);

        result.IsSuccess.ShouldBeTrue();
        result.Value.ShouldBe(store.Report);
        store.Query.ShouldBe(query);
        store.ReadCount.ShouldBe(1);
    }

    [Fact]
    public async Task Execute_SellerIsRefusedBeforeStoreRead()
    {
        var store = new RecordingSalesReportStore();
        var handler = CreateHandler(store, Role.Seller);

        var result = await handler.ExecuteAsync(
            new SalesAnalysisQuery(
                new ReportingDateRange(new DateOnly(2026, 11, 1), new DateOnly(2026, 11, 30)),
                new DateOnly(2026, 11, 30),
                60),
            TestContext.Current.CancellationToken);

        result.IsSuccess.ShouldBeFalse();
        result.Error.Code.ShouldBe("Auth.Forbidden");
        store.ReadCount.ShouldBe(0);
    }

    [Fact]
    public async Task Execute_InvalidDeadStockThresholdIsRejectedBeforeStoreRead()
    {
        var store = new RecordingSalesReportStore();
        var handler = CreateHandler(store, Role.Owner);

        var result = await handler.ExecuteAsync(
            new SalesAnalysisQuery(
                new ReportingDateRange(new DateOnly(2026, 11, 1), new DateOnly(2026, 11, 30)),
                new DateOnly(2026, 11, 30),
                0),
            TestContext.Current.CancellationToken);

        result.IsSuccess.ShouldBeFalse();
        result.Error.Code.ShouldBe("Reports.Analysis.InvalidQuery");
        store.ReadCount.ShouldBe(0);
    }

    private static GetSalesAnalysisHandler CreateHandler(
        RecordingSalesReportStore store,
        Role role)
    {
        var user = new TestCurrentUser(role);
        return new GetSalesAnalysisHandler(store, new AuthorizationService(user));
    }

    private sealed class RecordingSalesReportStore : ISalesReportStore
    {
        public SalesAnalysisReport Report { get; } = new(
            [],
            [],
            [],
            new GrossMarginSummary(0, 0, 0, 0, 0),
            []);

        public int ReadCount { get; private set; }

        public SalesAnalysisQuery? Query { get; private set; }

        public Task<(SalesPeriodTotals Current, SalesPeriodTotals Previous)> GetCompletedSalesTotalsAsync(
            ReportingDateRange currentPeriod,
            ReportingDateRange previousPeriod,
            CancellationToken cancellationToken) =>
            Task.FromResult((new SalesPeriodTotals(0, 0), new SalesPeriodTotals(0, 0)));

        public Task<IReadOnlyList<SalesReportCategory>> GetSalesReportCategoriesAsync(
            CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<SalesReportCategory>>([]);

        public Task<IReadOnlyList<TopSellingProduct>> GetTopSellingProductsAsync(
            TopSellingProductsQuery query,
            CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<TopSellingProduct>>([]);

        public Task<SalesAnalysisReport> GetSalesAnalysisAsync(
            SalesAnalysisQuery query,
            CancellationToken cancellationToken)
        {
            ReadCount++;
            Query = query;
            return Task.FromResult(Report);
        }
    }

    private sealed class TestCurrentUser(Role role) : ICurrentUser
    {
        public long Id => 42;

        public Role Role { get; } = role;

        public bool MustChangePassword => false;
    }
}
