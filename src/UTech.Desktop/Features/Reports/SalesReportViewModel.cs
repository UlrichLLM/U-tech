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

public sealed partial class SalesReportViewModel(
    GetSalesPerformanceHandler handler,
    ICurrentUser currentUser,
    IBusinessClock businessClock) : ObservableObject
{
    private static readonly CultureInfo FrenchCulture = CultureInfo.GetCultureInfo("fr-FR");

    public IReadOnlyList<KeyValuePair<ReportingPeriodKind, string>> PeriodOptions { get; } =
    [
        new(ReportingPeriodKind.Day, Strings.ReportPeriodDay),
        new(ReportingPeriodKind.IsoWeek, Strings.ReportPeriodWeek),
        new(ReportingPeriodKind.Month, Strings.ReportPeriodMonth),
        new(ReportingPeriodKind.Year, Strings.ReportPeriodYear),
        new(ReportingPeriodKind.Custom, Strings.ReportPeriodCustom)
    ];

    [ObservableProperty]
    private ReportingPeriodKind _selectedPeriodKind = ReportingPeriodKind.Day;

    [ObservableProperty]
    private DateTime? _referenceDate = businessClock.Today.ToDateTime(TimeOnly.MinValue);

    [ObservableProperty]
    private DateTime? _customFromDate;

    [ObservableProperty]
    private DateTime? _customToDate;

    [ObservableProperty]
    private SalesPerformanceReport? _report;

    [ObservableProperty]
    private bool _isBusy;

    [ObservableProperty]
    private string _errorMessage = string.Empty;

    [ObservableProperty]
    private string _currentRevenueText = string.Empty;

    [ObservableProperty]
    private string _previousRevenueText = string.Empty;

    [ObservableProperty]
    private string _revenueChangeText = string.Empty;

    [ObservableProperty]
    private string _revenueChangePercentText = string.Empty;

    [ObservableProperty]
    private string _averageBasketText = string.Empty;

    [ObservableProperty]
    private bool _hasNoSales;

    public bool CanViewReport =>
        currentUser.Id > 0
        && !currentUser.MustChangePassword
        && Permissions.For(currentUser.Role).Contains(Permission.ViewSalesHistory);

    public bool IsCustomPeriod => SelectedPeriodKind == ReportingPeriodKind.Custom;

    public bool HasReport => Report is not null;

    partial void OnSelectedPeriodKindChanged(ReportingPeriodKind value)
        => OnPropertyChanged(nameof(IsCustomPeriod));

    partial void OnReportChanged(SalesPerformanceReport? value)
        => OnPropertyChanged(nameof(HasReport));

    [RelayCommand]
    private async Task LoadReportAsync()
    {
        if (IsBusy)
        {
            return;
        }

        ErrorMessage = string.Empty;
        if (!TryBuildPeriod(out var period))
        {
            return;
        }

        IsBusy = true;
        try
        {
            var result = await handler.ExecuteAsync(period, CancellationToken.None);
            if (!result.IsSuccess)
            {
                ErrorMessage = result.Error.Message;
                return;
            }

            Report = result.Value;
            var summary = Report.Summary;
            CurrentRevenueText = MoneyFormatter.FormatAriary(summary.RevenueAr);
            PreviousRevenueText = MoneyFormatter.FormatAriary(summary.PreviousRevenueAr);
            RevenueChangeText = FormatChange(summary.RevenueChangeAr);
            RevenueChangePercentText = summary.RevenueChangePercent is { } percent
                ? $"{percent.ToString("+0.##;-0.##;0.##", FrenchCulture)} %"
                : Strings.ReportNotComparable;
            AverageBasketText = MoneyFormatter.FormatAriary(summary.AverageBasketAr);
            HasNoSales = summary.SaleCount == 0;
        }
        finally
        {
            IsBusy = false;
        }
    }

    public void Clear()
    {
        Report = null;
        CurrentRevenueText = string.Empty;
        PreviousRevenueText = string.Empty;
        RevenueChangeText = string.Empty;
        RevenueChangePercentText = string.Empty;
        AverageBasketText = string.Empty;
        HasNoSales = false;
        ErrorMessage = string.Empty;
    }

    private bool TryBuildPeriod(out ReportingDateRange period)
    {
        if (SelectedPeriodKind == ReportingPeriodKind.Custom)
        {
            if (CustomFromDate is not { } fromDate
                || CustomToDate is not { } toDate
                || DateOnly.FromDateTime(toDate) < DateOnly.FromDateTime(fromDate))
            {
                ErrorMessage = Strings.ReportInvalidCustomPeriod;
                period = default;
                return false;
            }

            period = new ReportingDateRange(
                DateOnly.FromDateTime(fromDate),
                DateOnly.FromDateTime(toDate));
            return true;
        }

        if (ReferenceDate is not { } referenceDate)
        {
            ErrorMessage = Strings.ReportInvalidReferenceDate;
            period = default;
            return false;
        }

        period = ReportingPeriodCalculator.GetRange(
            SelectedPeriodKind,
            DateOnly.FromDateTime(referenceDate));
        return true;
    }

    private static string FormatChange(long amountAr)
    {
        var amount = MoneyFormatter.FormatAriary(amountAr);
        return amountAr > 0 ? $"+{amount}" : amount;
    }
}
