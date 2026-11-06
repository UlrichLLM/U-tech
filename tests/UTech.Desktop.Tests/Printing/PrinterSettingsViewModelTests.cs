using UTech.Application.Abstractions;
using UTech.Application.Features.Printing;
using UTech.Application.Features.Sales;
using UTech.Desktop.Features.Printing;
using UTech.Desktop.Resources;
using UTech.Domain.Common;

namespace UTech.Desktop.Tests.Printing;

public sealed class PrinterSettingsViewModelTests
{
    [Fact]
    public async Task Initialize_LoadsInstalledPrintersAndSavedConfiguration()
    {
        var store = new MemoryPrinterSettingsStore
        {
            Settings = new PrinterSettings("Thermal-80", 48, 19, 858)
        };
        var viewModel = CreateViewModel(store);

        await viewModel.InitializeAsync(TestContext.Current.CancellationToken);

        Assert.Equal(["Thermal-80", "Office"], viewModel.InstalledPrinters);
        Assert.Equal("Thermal-80", viewModel.PrinterName);
        Assert.Equal(48, viewModel.ReceiptColumns);
        Assert.Equal(19, viewModel.EscPosCodePageIndex);
        Assert.Equal(858, viewModel.DotNetCodePage);
    }

    [Fact]
    public async Task Save_PersistsSelectedConfiguration()
    {
        var store = new MemoryPrinterSettingsStore();
        var viewModel = CreateViewModel(store);
        await viewModel.InitializeAsync(TestContext.Current.CancellationToken);
        viewModel.PrinterName = "Office";
        viewModel.ReceiptColumns = 42;
        viewModel.EscPosCodePageIndex = 19;
        viewModel.DotNetCodePage = 858;

        await viewModel.SaveCommand.ExecuteAsync(null);

        Assert.Equal(new PrinterSettings("Office", 42, 19, 858), store.Settings);
        Assert.Equal(Strings.PrinterSettingsSaved, viewModel.SuccessMessage);
    }

    [Fact]
    public async Task PrintTestPage_SendsConfiguredWidthAndBarcodeToPrinter()
    {
        var printer = new MemoryReceiptPrinter();
        var viewModel = CreateViewModel(new MemoryPrinterSettingsStore(), printer);
        await viewModel.InitializeAsync(TestContext.Current.CancellationToken);
        viewModel.PrinterName = "Thermal-80";
        viewModel.ReceiptColumns = 48;

        await viewModel.PrintTestPageCommand.ExecuteAsync(null);

        Assert.Equal(1, printer.PrintCount);
        Assert.Equal(48, printer.Document?.Columns);
        Assert.Equal("Thermal-80", printer.Settings?.PrinterName);
        Assert.Contains(printer.Document!.Blocks, block => block is ReceiptBarcodeBlock);
        Assert.Contains(printer.Document.Blocks, block => block is ReceiptCutBlock);
        Assert.Equal(Strings.PrinterTestSent, viewModel.SuccessMessage);
    }

    [Fact]
    public async Task PrintTestPage_WhenPrinterFails_ShowsFailure()
    {
        var printer = new MemoryReceiptPrinter
        {
            PrintResult = Result.Failure(new Error("Printing.Failed", "Impression impossible."))
        };
        var viewModel = CreateViewModel(new MemoryPrinterSettingsStore(), printer);
        await viewModel.InitializeAsync(TestContext.Current.CancellationToken);

        await viewModel.PrintTestPageCommand.ExecuteAsync(null);

        Assert.Equal("Impression impossible.", viewModel.ErrorMessage);
        Assert.Empty(viewModel.SuccessMessage);
    }

    private static PrinterSettingsViewModel CreateViewModel(
        MemoryPrinterSettingsStore store,
        MemoryReceiptPrinter? printer = null)
    {
        printer ??= new MemoryReceiptPrinter();
        var authorization = new AllowAllAuthorizationService();
        return new PrinterSettingsViewModel(
            new PrinterSettingsHandler(store, new AllowAllAuthorizationService()),
            new TestReceiptPrinterHandler(printer, authorization),
            new MemoryPrinterCatalog());
    }

    private sealed class MemoryPrinterSettingsStore : IPrinterSettingsStore
    {
        public PrinterSettings Settings { get; set; } = new(null, 42, 19, 858);

        public Task<PrinterSettings> GetAsync(CancellationToken cancellationToken) =>
            Task.FromResult(Settings);

        public Task SaveAsync(PrinterSettings settings, CancellationToken cancellationToken)
        {
            Settings = settings;
            return Task.CompletedTask;
        }
    }

    private sealed class MemoryPrinterCatalog : IInstalledPrinterCatalog
    {
        public IReadOnlyList<string> GetInstalledPrinters() => ["Thermal-80", "Office"];
    }

    private sealed class AllowAllAuthorizationService : IAuthorizationService
    {
        public Result Ensure(UTech.Domain.Identity.Permission permission) => Result.Success();
    }

    private sealed class MemoryReceiptPrinter : IReceiptPrinter
    {
        public int PrintCount { get; private set; }
        public ReceiptDocument? Document { get; private set; }
        public PrinterSettings? Settings { get; private set; }
        public Result PrintResult { get; init; } = Result.Success();

        public Task<Result> PrintAsync(
            ReceiptDocument document,
            PrinterSettings settings,
            CancellationToken cancellationToken)
        {
            PrintCount++;
            Document = document;
            Settings = settings;
            return Task.FromResult(PrintResult);
        }
    }
}
