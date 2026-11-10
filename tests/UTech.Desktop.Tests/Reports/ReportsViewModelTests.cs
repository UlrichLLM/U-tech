using UTech.Application.Abstractions;
using UTech.Application.Authorization;
using UTech.Application.Features.Reports;
using UTech.Desktop.Features.Reports;
using UTech.Domain.Common;
using UTech.Domain.Identity;
using UTech.Domain.Reporting;

namespace UTech.Desktop.Tests.Reports;

public sealed class ReportsViewModelTests
{
    [Fact]
    public async Task LoadReport_FormatsBreakdownsMarginAndDeadStock()
    {
        var report = new SalesAnalysisReport(
            [new SalesBreakdownItem("T-shirts", 2, 4, 183_000)],
            [new SalesBreakdownItem("Vendeur", 2, 4, 183_000)],
            [new PaymentMethodSales("Espèces", 2, 100_000)],
            new GrossMarginSummary(83_000, 3, 5, 1, 2),
            [new DeadStockVariant("Polo", "Polos", "Noir · M", 5, null, null)]);
        var store = new RecordingSalesReportStore(report);
        var viewModel = CreateViewModel(store);
        viewModel.DeadStockDays = 90;

        await viewModel.LoadReportCommand.ExecuteAsync(null);

        Assert.Equal(
            new ReportingDateRange(new DateOnly(2026, 11, 6), new DateOnly(2026, 11, 6)),
            store.AnalysisQuery?.Period);
        Assert.Equal(new DateOnly(2026, 11, 6), store.AnalysisQuery?.AsOfDate);
        Assert.Equal(90, store.AnalysisQuery?.DeadStockDays);
        Assert.Equal("83\u00A0000 Ar", viewModel.GrossMarginText);
        Assert.Equal("5", viewModel.CostedQuantityText);
        Assert.Equal("3", viewModel.CostedLineCountText);
        Assert.Equal("2", viewModel.UncostedQuantityText);
        Assert.Equal("1", viewModel.UncostedLineCountText);
        Assert.Equal("183\u00A0000 Ar", Assert.Single(viewModel.CategorySales).RevenueText);
        Assert.Equal("183\u00A0000 Ar", Assert.Single(viewModel.SellerSales).RevenueText);
        Assert.Equal("100\u00A0000 Ar", Assert.Single(viewModel.PaymentMethodSales).AmountText);
        var deadStock = Assert.Single(viewModel.DeadStock);
        Assert.Equal("Aucune vente", deadStock.LastSaleText);
        Assert.Equal("5", deadStock.QuantityText);
        Assert.False(viewModel.HasNoDeadStock);
    }

    [Fact]
    public async Task LoadReport_ProjectsBreakdownsToRevenueChartSeries()
    {
        var report = new SalesAnalysisReport(
            [
                new SalesBreakdownItem("T-shirts", 2, 4, 183_000),
                new SalesBreakdownItem("Polos", 1, 2, 97_000)
            ],
            [new SalesBreakdownItem("Vendeur", 2, 6, 280_000)],
            [
                new PaymentMethodSales("Espèces", 2, 180_000),
                new PaymentMethodSales("Mobile Money", 1, 100_000)
            ],
            new GrossMarginSummary(83_000, 3, 5, 1, 2),
            []);
        var viewModel = CreateViewModel(new RecordingSalesReportStore(report));

        await viewModel.LoadReportCommand.ExecuteAsync(null);

        Assert.Equal("T-shirts", viewModel.CategoryChartSeries[0].Name);
        Assert.Equal(new long[] { 183_000 }, viewModel.CategoryChartSeries[0].Values);
        Assert.Equal("Polos", viewModel.CategoryChartSeries[1].Name);
        Assert.Equal(new long[] { 97_000 }, viewModel.CategoryChartSeries[1].Values);
        Assert.Equal("Vendeur", Assert.Single(viewModel.SellerChartSeries).Name);
        Assert.Equal(new long[] { 280_000 }, viewModel.SellerChartSeries[0].Values);
        Assert.Equal("Espèces", viewModel.PaymentMethodChartSeries[0].Name);
        Assert.Equal(new long[] { 180_000 }, viewModel.PaymentMethodChartSeries[0].Values);
        Assert.Equal("Mobile Money", viewModel.PaymentMethodChartSeries[1].Name);
        Assert.Equal(new long[] { 100_000 }, viewModel.PaymentMethodChartSeries[1].Values);
    }

    [Fact]
    public async Task ExportCsv_AfterLoadingReport_DeliversFullReportForSelectedPeriod()
    {
        var report = new SalesAnalysisReport(
            [new SalesBreakdownItem("T-shirts", 2, 4, 183_000)],
            [new SalesBreakdownItem("Vendeur", 2, 4, 183_000)],
            [new PaymentMethodSales("Espèces", 2, 183_000)],
            new GrossMarginSummary(83_000, 2, 4, 0, 0),
            []);
        var delivery = new RecordingReportCsvFileDelivery();
        var viewModel = CreateViewModel(
            new RecordingSalesReportStore(report),
            reportCsvFileDelivery: delivery);
        viewModel.SelectedPeriodKind = ReportingPeriodKind.Month;
        viewModel.ReferenceDate = new DateTime(2026, 11, 6);

        Assert.False(viewModel.ExportCsvCommand.CanExecute(null));
        await viewModel.LoadReportCommand.ExecuteAsync(null);
        Assert.True(viewModel.ExportCsvCommand.CanExecute(null));
        await viewModel.ExportCsvCommand.ExecuteAsync(null);

        Assert.Equal(1, delivery.SaveCount);
        Assert.NotNull(delivery.File);
        Assert.Contains("2026-11-01", delivery.File!.FileName, StringComparison.Ordinal);
        Assert.Equal(string.Empty, viewModel.ErrorMessage);
    }

    [Fact]
    public async Task ExportCsv_WhenFileDeliveryFails_ShowsTheFailure()
    {
        var failure = new Error("Reports.CsvOutput.Failed", "Impossible d'enregistrer.");
        var delivery = new RecordingReportCsvFileDelivery { SaveResult = Result.Failure(failure) };
        var viewModel = CreateViewModel(
            new RecordingSalesReportStore(new SalesAnalysisReport(
                [], [], [], new GrossMarginSummary(0, 0, 0, 0, 0), [])),
            reportCsvFileDelivery: delivery);
        await viewModel.LoadReportCommand.ExecuteAsync(null);

        await viewModel.ExportCsvCommand.ExecuteAsync(null);

        Assert.Equal(failure.Message, viewModel.ErrorMessage);
        Assert.False(viewModel.IsBusy);
    }

    [Fact]
    public async Task LoadReport_EmptyReportShowsExplicitEmptyStates()
    {
        var viewModel = CreateViewModel(new RecordingSalesReportStore());

        await viewModel.LoadReportCommand.ExecuteAsync(null);

        Assert.True(viewModel.HasNoCategorySales);
        Assert.True(viewModel.HasNoSellerSales);
        Assert.True(viewModel.HasNoPaymentSales);
        Assert.True(viewModel.HasNoDeadStock);
        Assert.Empty(viewModel.CategoryChartSeries);
        Assert.Empty(viewModel.SellerChartSeries);
        Assert.Empty(viewModel.PaymentMethodChartSeries);
    }

    [Fact]
    public async Task LoadReport_InvalidDeadStockDaysDoesNotReadStore()
    {
        var store = new RecordingSalesReportStore();
        var viewModel = CreateViewModel(store);
        viewModel.DeadStockDays = 0;

        await viewModel.LoadReportCommand.ExecuteAsync(null);

        Assert.Equal(0, store.ReadCount);
        Assert.False(string.IsNullOrWhiteSpace(viewModel.ErrorMessage));
    }

    [Fact]
    public async Task Clear_RemovesLoadedReportData()
    {
        var viewModel = CreateViewModel(new RecordingSalesReportStore(new SalesAnalysisReport(
            [new SalesBreakdownItem("T-shirts", 2, 4, 183_000)],
            [new SalesBreakdownItem("Vendeur", 2, 4, 183_000)],
            [new PaymentMethodSales("Espèces", 2, 100_000)],
            new GrossMarginSummary(83_000, 3, 5, 1, 2),
            [new DeadStockVariant("Polo", "Polos", "Noir · M", 5, null, null)])));
        await viewModel.LoadReportCommand.ExecuteAsync(null);

        viewModel.Clear();

        Assert.Empty(viewModel.CategorySales);
        Assert.Empty(viewModel.SellerSales);
        Assert.Empty(viewModel.PaymentMethodSales);
        Assert.Empty(viewModel.DeadStock);
        Assert.Empty(viewModel.CategoryChartSeries);
        Assert.Empty(viewModel.SellerChartSeries);
        Assert.Empty(viewModel.PaymentMethodChartSeries);
        Assert.Equal(string.Empty, viewModel.GrossMarginText);
        Assert.False(viewModel.ExportCsvCommand.CanExecute(null));
        Assert.False(viewModel.HasNoCategorySales);
        Assert.False(viewModel.HasNoSellerSales);
        Assert.False(viewModel.HasNoPaymentSales);
        Assert.False(viewModel.HasNoDeadStock);
    }

    [Fact]
    public void CanViewReport_RequiresReportPermission()
    {
        Assert.True(CreateViewModel(new RecordingSalesReportStore(), Role.Owner).CanViewReport);
        Assert.False(CreateViewModel(new RecordingSalesReportStore(), Role.Seller).CanViewReport);
        Assert.False(CreateViewModel(new RecordingSalesReportStore(), Role.Seller).ExportCsvCommand.CanExecute(null));
    }

    private static ReportsViewModel CreateViewModel(
        RecordingSalesReportStore store,
        Role role = Role.Owner,
        RecordingReportCsvFileDelivery? reportCsvFileDelivery = null)
    {
        var user = new TestCurrentUser(role);
        return new ReportsViewModel(
            new GetSalesAnalysisHandler(store, new AuthorizationService(user)),
            user,
            new FixedBusinessClock(new DateOnly(2026, 11, 6)),
            reportCsvFileDelivery ?? new RecordingReportCsvFileDelivery());
    }

    private sealed class RecordingReportCsvFileDelivery : IReportCsvFileDelivery
    {
        public int SaveCount { get; private set; }

        public ReportCsvFile? File { get; private set; }

        public Result SaveResult { get; init; } = Result.Success();

        public Task<Result> SaveAsync(ReportCsvFile file, CancellationToken cancellationToken)
        {
            SaveCount++;
            File = file;
            return Task.FromResult(SaveResult);
        }
    }

    private sealed class RecordingSalesReportStore(SalesAnalysisReport? report = null)
        : ISalesReportStore
    {
        public int ReadCount { get; private set; }

        public SalesAnalysisQuery? AnalysisQuery { get; private set; }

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
            AnalysisQuery = query;
            return Task.FromResult(report ?? new SalesAnalysisReport(
                [],
                [],
                [],
                new GrossMarginSummary(0, 0, 0, 0, 0),
                []));
        }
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
