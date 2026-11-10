using Shouldly;
using UTech.Application.Abstractions;
using UTech.Application.Authorization;
using UTech.Application.Features.Reports;
using UTech.Domain.Catalog;
using UTech.Domain.Identity;
using UTech.Domain.Reporting;

namespace UTech.Application.Tests.Reports;

public sealed class GetTopSellingProductsHandlerTests
{
    [Fact]
    public async Task Execute_OwnerRequestsTopProductsWithAllFilters()
    {
        var store = new RecordingSalesReportStore();
        var handler = CreateHandler(store, Role.Owner);
        var query = new TopSellingProductsQuery(
            new ReportingDateRange(new DateOnly(2026, 11, 1), new DateOnly(2026, 11, 30)),
            4,
            ProductGender.Women,
            GroupByVariant: true,
            TopSellingProductsSort.Quantity);

        var result = await handler.ExecuteAsync(query, TestContext.Current.CancellationToken);

        result.IsSuccess.ShouldBeTrue();
        store.ProductQuery.ShouldBe(query);
        result.Value.Count.ShouldBeLessThanOrEqualTo(TopSellingProductsQuery.MaximumResultCount);
    }

    [Fact]
    public async Task Execute_SellerIsRefusedBeforeStoreRead()
    {
        var store = new RecordingSalesReportStore();
        var handler = CreateHandler(store, Role.Seller);

        var result = await handler.ExecuteAsync(
            new TopSellingProductsQuery(
                new ReportingDateRange(new DateOnly(2026, 11, 1), new DateOnly(2026, 11, 30)),
                null,
                null,
                GroupByVariant: false,
                TopSellingProductsSort.Quantity),
            TestContext.Current.CancellationToken);

        result.IsSuccess.ShouldBeFalse();
        result.Error.Code.ShouldBe("Auth.Forbidden");
        store.ProductReadCount.ShouldBe(0);
    }

    [Fact]
    public async Task Execute_InvalidFiltersAreRejectedBeforeStoreRead()
    {
        var store = new RecordingSalesReportStore();
        var handler = CreateHandler(store, Role.Owner);

        var result = await handler.ExecuteAsync(
            new TopSellingProductsQuery(
                new ReportingDateRange(new DateOnly(2026, 11, 1), new DateOnly(2026, 11, 2)),
                0,
                (ProductGender)999,
                GroupByVariant: false,
                TopSellingProductsSort.Quantity),
            TestContext.Current.CancellationToken);

        result.IsSuccess.ShouldBeFalse();
        result.Error.Code.ShouldBe("Reports.TopProducts.InvalidQuery");
        store.ProductReadCount.ShouldBe(0);
    }

    [Fact]
    public async Task GetCategoryOptions_OwnerCanLoadCategories()
    {
        var store = new RecordingSalesReportStore();
        var handler = CreateHandler(store, Role.Owner);

        var result = await handler.GetCategoryOptionsAsync(TestContext.Current.CancellationToken);

        result.IsSuccess.ShouldBeTrue();
        result.Value.ShouldBe(store.Categories);
        store.CategoryReadCount.ShouldBe(1);
    }

    private static GetTopSellingProductsHandler CreateHandler(
        RecordingSalesReportStore store,
        Role role)
    {
        var user = new TestCurrentUser(role);
        return new GetTopSellingProductsHandler(store, new AuthorizationService(user));
    }

    private sealed class RecordingSalesReportStore : ISalesReportStore
    {
        public IReadOnlyList<SalesReportCategory> Categories { get; } =
        [
            new SalesReportCategory(4, "Pantalons")
        ];

        public int ProductReadCount { get; private set; }

        public int CategoryReadCount { get; private set; }

        public TopSellingProductsQuery? ProductQuery { get; private set; }

        public Task<(SalesPeriodTotals Current, SalesPeriodTotals Previous)> GetCompletedSalesTotalsAsync(
            ReportingDateRange currentPeriod,
            ReportingDateRange previousPeriod,
            CancellationToken cancellationToken) =>
            Task.FromResult((new SalesPeriodTotals(0, 0), new SalesPeriodTotals(0, 0)));

        public Task<IReadOnlyList<SalesReportCategory>> GetSalesReportCategoriesAsync(
            CancellationToken cancellationToken)
        {
            CategoryReadCount++;
            return Task.FromResult(Categories);
        }

        public Task<IReadOnlyList<TopSellingProduct>> GetTopSellingProductsAsync(
            TopSellingProductsQuery query,
            CancellationToken cancellationToken)
        {
            ProductReadCount++;
            ProductQuery = query;
            return Task.FromResult<IReadOnlyList<TopSellingProduct>>([]);
        }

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
