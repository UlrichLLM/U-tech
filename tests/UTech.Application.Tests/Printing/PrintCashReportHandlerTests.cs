using Shouldly;
using UTech.Application.Abstractions;
using UTech.Application.Authorization;
using UTech.Application.Features.Cash;
using UTech.Application.Features.Printing;
using UTech.Application.Features.Sales;
using UTech.Domain.Cash;
using UTech.Domain.Common;
using UTech.Domain.Identity;

namespace UTech.Application.Tests.Printing;

public sealed class PrintCashReportHandlerTests
{
    [Fact]
    public async Task PrintRemittanceSlip_WhenAuthorized_PrintsReceiptDocument()
    {
        var printer = new MemoryReceiptPrinter();
        var settings = new MemoryPrinterSettingsStore();
        var handler = CreateHandler(Role.Seller, printer, settings);

        var result = await handler.PrintRemittanceSlipAsync(
            CreateSlip(),
            CreateLabels(),
            TestContext.Current.CancellationToken);

        result.IsSuccess.ShouldBeTrue();
        printer.PrintCount.ShouldBe(1);
        printer.Document.ShouldNotBeNull();
        TextPreviewRenderer.Render(printer.Document!).ShouldContain("BORDEREAU DE VERSEMENT");
    }

    [Fact]
    public async Task PrintDailySummary_WhenPrinterIsNotConfigured_ReturnsPreview()
    {
        var printer = new MemoryReceiptPrinter();
        var settings = new MemoryPrinterSettingsStore
        {
            Settings = new PrinterSettings(null, 42, 19, 858)
        };
        var handler = CreateHandler(Role.Owner, printer, settings);

        var result = await handler.PrintDailySummaryAsync(
            CreateSummary(),
            new DateOnly(2026, 11, 5),
            CreateLabels(),
            TestContext.Current.CancellationToken);

        result.IsSuccess.ShouldBeFalse();
        result.Error.Code.ShouldBe("Printer.Unavailable");
        result.TextPreview.ShouldNotBeNull();
        result.TextPreview!.ShouldContain("RECAPITULATIF DE FIN DE JOURNEE");
        printer.PrintCount.ShouldBe(0);
    }

    [Fact]
    public async Task PrintDailySummary_WhenSettingsAreInvalidDoesNotPrint()
    {
        var printer = new MemoryReceiptPrinter();
        var settings = new MemoryPrinterSettingsStore
        {
            Settings = new PrinterSettings("Thermal-80", 19, 19, 858)
        };
        var handler = CreateHandler(Role.Owner, printer, settings);

        var result = await handler.PrintDailySummaryAsync(
            CreateSummary(),
            new DateOnly(2026, 11, 5),
            CreateLabels(),
            TestContext.Current.CancellationToken);

        result.Error.Code.ShouldBe("Printing.InvalidSettings");
        printer.PrintCount.ShouldBe(0);
    }

    [Fact]
    public async Task PrintDailySummary_WhenUserIsNotSignedIn_DoesNotReadSettingsOrPrint()
    {
        var user = new TestCurrentUser(Role.Seller, 0);
        var printer = new MemoryReceiptPrinter();
        var settings = new MemoryPrinterSettingsStore();
        var handler = new PrintCashReportHandler(
            printer,
            settings,
            new AuthorizationService(user));

        var result = await handler.PrintDailySummaryAsync(
            CreateSummary(),
            new DateOnly(2026, 11, 5),
            CreateLabels(),
            TestContext.Current.CancellationToken);

        result.Error.Code.ShouldBe("Auth.Forbidden");
        settings.ReadCount.ShouldBe(0);
        printer.PrintCount.ShouldBe(0);
    }

    private static PrintCashReportHandler CreateHandler(
        Role role,
        MemoryReceiptPrinter printer,
        MemoryPrinterSettingsStore settings)
    {
        var user = new TestCurrentUser(role, 42);
        return new PrintCashReportHandler(
            printer,
            settings,
            new AuthorizationService(user));
    }

    private static CashRemittanceSlip CreateSlip() => new(
        12,
        new DateOnly(2026, 11, 5),
        "Rivo",
        20_000,
        112_000,
        111_000,
        -1_000,
        "Écart constaté",
        20_000,
        91_000,
        ["T-2026-000001"]);

    private static CashJournalSummary CreateSummary() => new(
        [],
        20_000,
        95_000,
        new Dictionary<string, long> { ["MVola"] = 15_000 },
        15_000,
        0,
        115_000,
        2,
        1,
        110_000);

    private static CashReportLabels CreateLabels() => new(
        "BORDEREAU DE VERSEMENT",
        "RECAPITULATIF DE FIN DE JOURNEE",
        "Date",
        "Session",
        "Vendeur",
        "Fond d'ouverture",
        "Espèces attendues",
        "Espèces comptées",
        "Écart",
        "Motif",
        "Fond laissé",
        "Montant du versement",
        "Tickets",
        "Aucun ticket",
        "Signature vendeur",
        "Signature propriétaire",
        "Ventes validées",
        "Ventes annulées",
        "CA du jour",
        "Espèces",
        "Mouvements de caisse",
        "Modes de paiement");

    private sealed class TestCurrentUser(Role role, long id) : ICurrentUser
    {
        public long Id { get; } = id;
        public Role Role { get; } = role;
        public bool MustChangePassword => false;
    }

    private sealed class MemoryPrinterSettingsStore : IPrinterSettingsStore
    {
        public PrinterSettings Settings { get; init; } = new("Thermal-80", 42, 19, 858);
        public int ReadCount { get; private set; }

        public Task<PrinterSettings> GetAsync(CancellationToken cancellationToken)
        {
            ReadCount++;
            return Task.FromResult(Settings);
        }

        public Task SaveAsync(PrinterSettings settings, CancellationToken cancellationToken) =>
            Task.CompletedTask;
    }

    private sealed class MemoryReceiptPrinter : IReceiptPrinter
    {
        public int PrintCount { get; private set; }
        public ReceiptDocument? Document { get; private set; }

        public Task<Result> PrintAsync(
            ReceiptDocument document,
            PrinterSettings settings,
            CancellationToken cancellationToken)
        {
            PrintCount++;
            Document = document;
            return Task.FromResult(Result.Success());
        }
    }
}
