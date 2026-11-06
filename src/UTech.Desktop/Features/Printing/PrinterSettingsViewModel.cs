using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using UTech.Application.Abstractions;
using UTech.Application.Features.Printing;
using UTech.Application.Features.Sales;
using UTech.Desktop.Resources;
using UTech.Domain.Catalog;

namespace UTech.Desktop.Features.Printing;

public sealed partial class PrinterSettingsViewModel(
    PrinterSettingsHandler settingsHandler,
    TestReceiptPrinterHandler testReceiptPrinterHandler,
    IInstalledPrinterCatalog printerCatalog) : ObservableObject
{
    public ObservableCollection<string> InstalledPrinters { get; } = [];

    public IReadOnlyList<int> ReceiptColumnOptions { get; } = [42, 48, 64];

    public IReadOnlyList<int> DotNetCodePageOptions { get; } = [437, 850, 858, 1252];

    [ObservableProperty]
    private string? _printerName;

    [ObservableProperty]
    private int _receiptColumns = 42;

    [ObservableProperty]
    private int _escPosCodePageIndex = 19;

    [ObservableProperty]
    private int _dotNetCodePage = 858;

    [ObservableProperty]
    private bool _isBusy;

    [ObservableProperty]
    private string _errorMessage = string.Empty;

    [ObservableProperty]
    private string _successMessage = string.Empty;

    public async Task InitializeAsync(CancellationToken cancellationToken)
    {
        ErrorMessage = string.Empty;
        SuccessMessage = string.Empty;
        InstalledPrinters.Clear();

        var result = await settingsHandler.GetAsync(cancellationToken);
        if (!result.IsSuccess)
        {
            ErrorMessage = result.Error.Message;
            return;
        }

        ApplySettings(result.Value);
        foreach (var printer in printerCatalog.GetInstalledPrinters())
        {
            InstalledPrinters.Add(printer);
        }

        if (PrinterName is not null
            && !InstalledPrinters.Contains(PrinterName, StringComparer.OrdinalIgnoreCase))
        {
            InstalledPrinters.Add(PrinterName);
        }
    }

    public void Clear()
    {
        InstalledPrinters.Clear();
        PrinterName = null;
        ReceiptColumns = 42;
        EscPosCodePageIndex = 19;
        DotNetCodePage = 858;
        ErrorMessage = string.Empty;
        SuccessMessage = string.Empty;
    }

    [RelayCommand]
    private async Task SaveAsync()
    {
        if (IsBusy)
        {
            return;
        }

        IsBusy = true;
        ErrorMessage = string.Empty;
        SuccessMessage = string.Empty;
        try
        {
            var result = await settingsHandler.SaveAsync(
                CreateSettings(),
                CancellationToken.None);
            if (!result.IsSuccess)
            {
                ErrorMessage = result.Error.Message;
                return;
            }

            SuccessMessage = Strings.PrinterSettingsSaved;
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    private async Task PrintTestPageAsync()
    {
        if (IsBusy)
        {
            return;
        }

        IsBusy = true;
        ErrorMessage = string.Empty;
        SuccessMessage = string.Empty;
        try
        {
            var result = await testReceiptPrinterHandler.ExecuteAsync(
                CreateTestDocument(),
                CreateSettings(),
                CancellationToken.None);
            if (!result.IsSuccess)
            {
                ErrorMessage = result.Error.Message;
                return;
            }

            SuccessMessage = Strings.PrinterTestSent;
        }
        finally
        {
            IsBusy = false;
        }
    }

    private PrinterSettings CreateSettings() =>
        new(PrinterName, ReceiptColumns, EscPosCodePageIndex, DotNetCodePage);

    private ReceiptDocument CreateTestDocument()
    {
        var barcode = InternalBarcode.FromPayload("200000000012");
        if (!barcode.IsSuccess)
        {
            throw new InvalidOperationException("The built-in test EAN-13 payload is invalid.");
        }

        return new ReceiptDocument(
            ReceiptColumns,
            [
                new ReceiptTextBlock(Strings.PrinterTestTitle, ReceiptTextAlignment.Center, ReceiptTextStyle.Emphasis),
                new ReceiptSeparatorBlock(),
                new ReceiptTextBlock(Strings.PrinterTestAccents, ReceiptTextAlignment.Center),
                new ReceiptTextBlock(Strings.PrinterTestBarcode, ReceiptTextAlignment.Center),
                new ReceiptBarcodeBlock(barcode.Value.Value),
                new ReceiptCutBlock()
            ]);
    }

    private void ApplySettings(PrinterSettings settings)
    {
        PrinterName = settings.PrinterName;
        ReceiptColumns = settings.ReceiptColumns;
        EscPosCodePageIndex = settings.EscPosCodePageIndex;
        DotNetCodePage = settings.DotNetCodePage;
    }
}
