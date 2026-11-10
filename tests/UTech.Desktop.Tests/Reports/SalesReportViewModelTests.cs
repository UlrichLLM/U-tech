using UTech.Application.Abstractions;
using UTech.Application.Authorization;
using UTech.Application.Features.Reports;
using UTech.Desktop.Features.Reports;
using UTech.Domain.Catalog;
using UTech.Domain.Identity;
using UTech.Domain.Reporting;

namespace UTech.Desktop.Tests.Reports;

public sealed class SalesReportViewModelTests
{
    [Fact]
    public void CanViewReport_RequiresOwnerPermission()
    {
        Assert.True(CreateViewModel(Role.Owner).CanViewReport);
        Assert.False(CreateViewModel(Role.Seller).CanViewReport);
    }

    [Fact]
    public async Task LoadReport_DefaultDayLoadsAndFormatsRevenueAndAverageBasket()
    {
        var store = new RecordingSalesReportStore(
            new SalesPeriodTotals(110_000, 3),
            new SalesPeriodTotals(100_000, 2));
        var viewModel = CreateViewModel(Role.Owner, store);

        await viewModel.LoadReportCommand.ExecuteAsync(null);

        Assert.Equal(new ReportingDateRange(
            new DateOnly(2026, 11, 6),
            new DateOnly(2026, 11, 6)), store.CurrentPeriod);
        Assert.Equal(new ReportingDateRange(
            new DateOnly(2026, 11, 5),
            new DateOnly(2026, 11, 5)), store.PreviousPeriod);
        Assert.Equal("110\u00A0000 Ar", viewModel.CurrentRevenueText);
        Assert.Equal("100\u00A0000 Ar", viewModel.PreviousRevenueText);
        Assert.Equal("+10\u00A0000 Ar", viewModel.RevenueChangeText);
        Assert.Equal("+10 %", viewModel.RevenueChangePercentText);
        Assert.Equal("36\u00A0667 Ar", viewModel.AverageBasketText);
        Assert.Empty(viewModel.ErrorMessage);
    }

    [Fact]
    public async Task LoadReport_MonthUsesFullMonthAndPreviousMonthOfEqualLength()
    {
        var store = new RecordingSalesReportStore();
        var viewModel = CreateViewModel(Role.Owner, store);
        viewModel.SelectedPeriodKind = ReportingPeriodKind.Month;

        await viewModel.LoadReportCommand.ExecuteAsync(null);

        Assert.Equal(new ReportingDateRange(
            new DateOnly(2026, 11, 1),
            new DateOnly(2026, 11, 30)), store.CurrentPeriod);
        Assert.Equal(new ReportingDateRange(
            new DateOnly(2026, 10, 2),
            new DateOnly(2026, 10, 31)), store.PreviousPeriod);
    }

    [Fact]
    public async Task LoadReport_CustomPeriodRequiresValidFromAndToDates()
    {
        var store = new RecordingSalesReportStore();
        var viewModel = CreateViewModel(Role.Owner, store);
        viewModel.SelectedPeriodKind = ReportingPeriodKind.Custom;
        viewModel.CustomFromDate = new DateTime(2026, 11, 7);
        viewModel.CustomToDate = new DateTime(2026, 11, 6);

        await viewModel.LoadReportCommand.ExecuteAsync(null);

        Assert.Equal(0, store.ReadCount);
        Assert.False(string.IsNullOrWhiteSpace(viewModel.ErrorMessage));
    }

    [Fact]
    public async Task LoadReport_EmptyPeriodsShowExplicitNoSalesAndNonComparablePercent()
    {
        var viewModel = CreateViewModel(Role.Owner);

        await viewModel.LoadReportCommand.ExecuteAsync(null);

        Assert.True(viewModel.HasNoSales);
        Assert.Equal("Non comparable", viewModel.RevenueChangePercentText);
        Assert.Equal("0 Ar", viewModel.AverageBasketText);
        Assert.True(viewModel.HasNoTopSellingProducts);
    }

    [Fact]
    public async Task LoadReport_LoadsTopProductsForSamePeriodAndFormatsValues()
    {
        var store = new RecordingSalesReportStore(
            products:
            [
                new TopSellingProduct(
                    "T-shirt coton",
                    "T-shirts",
                    ProductGender.Unisex,
                    null,
                    2,
                    50_000)
            ]);
        var viewModel = CreateViewModel(Role.Owner, store);

        await viewModel.LoadReportCommand.ExecuteAsync(null);

        Assert.Equal(store.CurrentPeriod, store.ProductQuery?.Period);
        var product = Assert.Single(viewModel.TopSellingProducts);
        Assert.Equal(1, product.Rank);
        Assert.Equal("Unisexe", product.GenderName);
        Assert.Equal("2", product.QuantityText);
        Assert.Equal("50\u00A0000 Ar", product.RevenueText);
        Assert.False(viewModel.HasNoTopSellingProducts);
    }

    [Fact]
    public async Task LoadReport_PassesAllTopProductFilters()
    {
        var store = new RecordingSalesReportStore();
        var viewModel = CreateViewModel(Role.Owner, store);
        viewModel.SelectedCategoryId = 4;
        viewModel.SelectedGender = ProductGender.Women;
        viewModel.GroupTopProductsByVariant = true;
        viewModel.SelectedTopSellingSort = TopSellingProductsSort.Revenue;

        await viewModel.LoadReportCommand.ExecuteAsync(null);

        Assert.Equal(4, store.ProductQuery?.CategoryId);
        Assert.Equal(ProductGender.Women, store.ProductQuery?.Gender);
        Assert.True(store.ProductQuery?.GroupByVariant);
        Assert.Equal(TopSellingProductsSort.Revenue, store.ProductQuery?.Sort);
    }

    [Fact]
    public async Task LoadReport_TopProductsErrorDoesNotHideSalesSummary()
    {
        var store = new RecordingSalesReportStore(
            new SalesPeriodTotals(110_000, 3),
            new SalesPeriodTotals(100_000, 2));
        var viewModel = CreateViewModel(Role.Owner, store);
        viewModel.SelectedTopSellingSort = (TopSellingProductsSort)999;

        await viewModel.LoadReportCommand.ExecuteAsync(null);

        Assert.Equal("110\u00A0000 Ar", viewModel.CurrentRevenueText);
        Assert.False(string.IsNullOrEmpty(viewModel.TopSellingProductsErrorMessage));
        Assert.Empty(viewModel.TopSellingProducts);
    }

    private static SalesReportViewModel CreateViewModel(
        Role role,
        RecordingSalesReportStore? store = null)
    {
        var user = new TestCurrentUser(role);
        var reportStore = store ?? new RecordingSalesReportStore();
        var handler = new GetSalesPerformanceHandler(
            reportStore,
            new AuthorizationService(user));
        var topSellingHandler = new GetTopSellingProductsHandler(
            reportStore,
            new AuthorizationService(user));
        return new SalesReportViewModel(
            handler,
            topSellingHandler,
            user,
            new FixedBusinessClock(new DateOnly(2026, 11, 6)));
    }

    private sealed class RecordingSalesReportStore(
        SalesPeriodTotals? current = null,
        SalesPeriodTotals? previous = null,
        IReadOnlyList<TopSellingProduct>? products = null) : ISalesReportStore
    {
        public int ReadCount { get; private set; }

        public IReadOnlyList<SalesReportCategory> Categories { get; } =
        [
            new SalesReportCategory(4, "Pantalons")
        ];

        public TopSellingProductsQuery? ProductQuery { get; private set; }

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
            Task.FromResult(Categories);

        public Task<IReadOnlyList<TopSellingProduct>> GetTopSellingProductsAsync(
            TopSellingProductsQuery query,
            CancellationToken cancellationToken)
        {
            ProductQuery = query;
            return Task.FromResult(products ?? (IReadOnlyList<TopSellingProduct>)[]);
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

    private sealed class FixedBusinessClock(DateOnly today) : IBusinessClock
    {
        public DateTime UtcNow => today.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);

        public DateOnly Today => today;

        public DateOnly ToBusinessDate(DateTime utc) => DateOnly.FromDateTime(utc);
    }
}
