using System.Collections.ObjectModel;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using UTech.Application.Abstractions;
using UTech.Application.Features.Reports;
using UTech.Desktop.Resources;
using UTech.Domain.Common;
using UTech.Domain.Identity;
using UTech.Domain.Reporting;

namespace UTech.Desktop.Features.Reports;

public sealed partial class ReportsViewModel(
    GetSalesAnalysisHandler handler,
    ICurrentUser currentUser,
    IBusinessClock businessClock,
    IReportCsvFileDelivery reportCsvFileDelivery) : ObservableObject
{
    private static readonly CultureInfo FrenchCulture = CultureInfo.GetCultureInfo("fr-FR");
    private SalesAnalysisReport? _loadedReport;
    private ReportingDateRange? _loadedPeriod;

    public IReadOnlyList<KeyValuePair<ReportingPeriodKind, string>> PeriodOptions { get; } =
    [
        new(ReportingPeriodKind.Day, Strings.ReportPeriodDay),
        new(ReportingPeriodKind.IsoWeek, Strings.ReportPeriodWeek),
        new(ReportingPeriodKind.Month, Strings.ReportPeriodMonth),
        new(ReportingPeriodKind.Year, Strings.ReportPeriodYear),
        new(ReportingPeriodKind.Custom, Strings.ReportPeriodCustom)
    ];

    public ObservableCollection<SalesBreakdownRow> CategorySales { get; } = [];

    public ObservableCollection<SalesBreakdownRow> SellerSales { get; } = [];

    public ObservableCollection<PaymentMethodSalesRow> PaymentMethodSales { get; } = [];

    public ObservableCollection<DeadStockVariantRow> DeadStock { get; } = [];

    public ObservableCollection<ReportChartSeries> CategoryChartSeries { get; } = [];

    public ObservableCollection<ReportChartSeries> SellerChartSeries { get; } = [];

    public ObservableCollection<ReportChartSeries> PaymentMethodChartSeries { get; } = [];

    [ObservableProperty]
    private ReportingPeriodKind _selectedPeriodKind = ReportingPeriodKind.Day;

    [ObservableProperty]
    private DateTime? _referenceDate = businessClock.Today.ToDateTime(TimeOnly.MinValue);

    [ObservableProperty]
    private DateTime? _customFromDate;

    [ObservableProperty]
    private DateTime? _customToDate;

    [ObservableProperty]
    private int _deadStockDays = 60;

    [ObservableProperty]
    private bool _isBusy;

    [ObservableProperty]
    private string _errorMessage = string.Empty;

    [ObservableProperty]
    private string _grossMarginText = string.Empty;

    [ObservableProperty]
    private string _costedLineCountText = string.Empty;

    [ObservableProperty]
    private string _costedQuantityText = string.Empty;

    [ObservableProperty]
    private string _uncostedLineCountText = string.Empty;

    [ObservableProperty]
    private string _uncostedQuantityText = string.Empty;

    [ObservableProperty]
    private bool _hasNoCategorySales;

    [ObservableProperty]
    private bool _hasNoSellerSales;

    [ObservableProperty]
    private bool _hasNoPaymentSales;

    [ObservableProperty]
    private bool _hasNoDeadStock;

    public bool CanViewReport =>
        currentUser.Id > 0
        && !currentUser.MustChangePassword
        && Permissions.For(currentUser.Role).Contains(Permission.ViewSalesHistory);

    public bool CanExportCsv => CanViewReport && _loadedReport is not null && !IsBusy;

    public bool IsCustomPeriod => SelectedPeriodKind == ReportingPeriodKind.Custom;

    partial void OnSelectedPeriodKindChanged(ReportingPeriodKind value)
        => OnPropertyChanged(nameof(IsCustomPeriod));

    partial void OnIsBusyChanged(bool value)
    {
        OnPropertyChanged(nameof(CanExportCsv));
        ExportCsvCommand.NotifyCanExecuteChanged();
    }

    public void Clear()
    {
        _loadedReport = null;
        _loadedPeriod = null;
        OnPropertyChanged(nameof(CanExportCsv));
        ExportCsvCommand.NotifyCanExecuteChanged();
        CategorySales.Clear();
        SellerSales.Clear();
        PaymentMethodSales.Clear();
        DeadStock.Clear();
        CategoryChartSeries.Clear();
        SellerChartSeries.Clear();
        PaymentMethodChartSeries.Clear();
        GrossMarginText = string.Empty;
        CostedLineCountText = string.Empty;
        CostedQuantityText = string.Empty;
        UncostedLineCountText = string.Empty;
        UncostedQuantityText = string.Empty;
        HasNoCategorySales = false;
        HasNoSellerSales = false;
        HasNoPaymentSales = false;
        HasNoDeadStock = false;
        ErrorMessage = string.Empty;
    }

    [RelayCommand]
    private async Task LoadReportAsync()
    {
        if (IsBusy)
        {
            return;
        }

        ErrorMessage = string.Empty;
        if (DeadStockDays < 1)
        {
            ErrorMessage = Strings.ReportInvalidDeadStockDays;
            return;
        }

        if (!ReportingPeriodSelection.TryBuild(
                SelectedPeriodKind,
                ReferenceDate,
                CustomFromDate,
                CustomToDate,
                out var period,
                out var periodError))
        {
            ErrorMessage = periodError;
            return;
        }

        IsBusy = true;
        try
        {
            var result = await handler.ExecuteAsync(
                new SalesAnalysisQuery(period, businessClock.Today, DeadStockDays),
                CancellationToken.None);
            if (!result.IsSuccess)
            {
                ErrorMessage = result.Error.Message;
                return;
            }

            _loadedReport = result.Value;
            _loadedPeriod = period;
            UpdateReport(result.Value);
            ExportCsvCommand.NotifyCanExecuteChanged();
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand(CanExecute = nameof(CanExportCsv))]
    private async Task ExportCsvAsync()
    {
        if (_loadedReport is null || _loadedPeriod is null || IsBusy)
        {
            return;
        }

        ErrorMessage = string.Empty;
        IsBusy = true;
        try
        {
            var file = ReportCsvBuilder.Build(_loadedReport, _loadedPeriod.Value);
            var result = await reportCsvFileDelivery.SaveAsync(file, CancellationToken.None);
            if (!result.IsSuccess)
            {
                ErrorMessage = result.Error.Message;
            }
        }
        finally
        {
            IsBusy = false;
        }
    }

    private void UpdateReport(SalesAnalysisReport report)
    {
        CategorySales.Clear();
        CategoryChartSeries.Clear();
        foreach (var item in report.ByCategory)
        {
            CategorySales.Add(ToBreakdownRow(item));
            CategoryChartSeries.Add(new(item.Name, [item.RevenueAr]));
        }

        SellerSales.Clear();
        SellerChartSeries.Clear();
        foreach (var item in report.BySeller)
        {
            SellerSales.Add(ToBreakdownRow(item));
            SellerChartSeries.Add(new(item.Name, [item.RevenueAr]));
        }

        PaymentMethodSales.Clear();
        PaymentMethodChartSeries.Clear();
        foreach (var item in report.ByPaymentMethod)
        {
            PaymentMethodSales.Add(new PaymentMethodSalesRow(
                item.PaymentMethodName,
                item.PaymentCount.ToString("N0", FrenchCulture),
                MoneyFormatter.FormatAriary(item.AmountAr)));
            PaymentMethodChartSeries.Add(new(item.PaymentMethodName, [item.AmountAr]));
        }

        DeadStock.Clear();
        foreach (var item in report.DeadStock)
        {
            DeadStock.Add(new DeadStockVariantRow(
                item.ProductName,
                item.CategoryName,
                item.VariantName,
                item.QuantityOnHand.ToString("N0", FrenchCulture),
                item.LastSoldOn?.ToString("d", FrenchCulture) ?? Strings.ReportNeverSold,
                item.DaysWithoutSale?.ToString("N0", FrenchCulture) ?? string.Empty));
        }

        GrossMarginText = MoneyFormatter.FormatAriary(report.GrossMargin.MarginAr);
        CostedLineCountText = report.GrossMargin.CostedLineCount.ToString("N0", FrenchCulture);
        CostedQuantityText = report.GrossMargin.CostedQuantity.ToString("N0", FrenchCulture);
        UncostedLineCountText = report.GrossMargin.UncostedLineCount.ToString("N0", FrenchCulture);
        UncostedQuantityText = report.GrossMargin.UncostedQuantity.ToString("N0", FrenchCulture);
        HasNoCategorySales = CategorySales.Count == 0;
        HasNoSellerSales = SellerSales.Count == 0;
        HasNoPaymentSales = PaymentMethodSales.Count == 0;
        HasNoDeadStock = DeadStock.Count == 0;
    }

    private static SalesBreakdownRow ToBreakdownRow(SalesBreakdownItem item) =>
        new(
            item.Name,
            item.SaleCount.ToString("N0", FrenchCulture),
            item.Quantity.ToString("N0", FrenchCulture),
            MoneyFormatter.FormatAriary(item.RevenueAr));
}
