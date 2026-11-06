using Shouldly;
using UTech.Application.Abstractions;
using UTech.Application.Authorization;
using UTech.Application.Features.Printing;
using UTech.Application.Features.Sales;
using UTech.Domain.Common;
using UTech.Domain.Identity;

namespace UTech.Application.Tests.Printing;

public sealed class PrintSaleReceiptHandlerTests
{
    [Theory]
    [InlineData(Role.Owner)]
    [InlineData(Role.Seller)]
    public async Task Execute_WhenAuthorized_PrintsReceiptFromCommittedSaleData(Role role)
    {
        var store = new MemoryReceiptStore();
        var printer = new MemoryReceiptPrinter();
        var handler = CreateHandler(role, store, printer);

        var result = await handler.ExecuteAsync(
            17,
            CreateLabels(),
            TestContext.Current.CancellationToken,
            isReprint: true);

        result.IsSuccess.ShouldBeTrue();
        store.LastSaleId.ShouldBe(17);
        store.LastActorUserId.ShouldBe(42);
        store.LastIsOwner.ShouldBe(role == Role.Owner);
        store.LastIsDuplicate.ShouldBeTrue();
        printer.PrintCount.ShouldBe(1);
        printer.Settings.ShouldBe(store.Data.PrinterSettings);
        printer.Document!.Blocks.OfType<ReceiptTextBlock>()
            .ShouldContain(block => block.Text.Contains("T-2026-000017", StringComparison.Ordinal));
    }

    [Fact]
    public async Task Execute_WhenUserIsNotSignedIn_DoesNotReadStoreOrPrint()
    {
        var user = new TestCurrentUser(Role.Seller, id: 0);
        var store = new MemoryReceiptStore();
        var printer = new MemoryReceiptPrinter();
        var handler = new PrintSaleReceiptHandler(
            store,
            printer,
            new AuthorizationService(user),
            user);

        var result = await handler.ExecuteAsync(17, CreateLabels(), TestContext.Current.CancellationToken);

        result.IsSuccess.ShouldBeFalse();
        result.Error.Code.ShouldBe("Auth.Forbidden");
        store.ReadCount.ShouldBe(0);
        printer.PrintCount.ShouldBe(0);
    }

    [Fact]
    public async Task Execute_WhenPrinterIsNotConfigured_ReturnsSettingsMessageAndTextPreview()
    {
        var store = new MemoryReceiptStore
        {
            Data = MemoryReceiptStore.CreateData() with
            {
                PrinterSettings = new PrinterSettings(null, 42, 19, 858)
            }
        };
        var printer = new MemoryReceiptPrinter();
        var result = await CreateHandler(Role.Owner, store, printer).ExecuteAsync(
            17,
            CreateLabels(),
            TestContext.Current.CancellationToken);

        result.IsSuccess.ShouldBeFalse();
        result.Error.Code.ShouldBe("Printer.Unavailable");
        result.Error.Message.ShouldContain("n'est configurée");
        result.TextPreview.ShouldNotBeNull();
        result.TextPreview!.ShouldContain("T-2026-000017");
        printer.PrintCount.ShouldBe(0);
    }

    [Fact]
    public async Task Execute_WhenPrinterFails_ReturnsFailureWithoutChangingCommittedSale()
    {
        var store = new MemoryReceiptStore();
        var printer = new MemoryReceiptPrinter
        {
            PrintResult = Result.Failure(new Error("Printing.Failed", "Impression indisponible."))
        };
        var handler = CreateHandler(Role.Seller, store, printer);

        var result = await handler.ExecuteAsync(17, CreateLabels(), TestContext.Current.CancellationToken);

        result.IsSuccess.ShouldBeFalse();
        result.Error.Code.ShouldBe("Printing.Failed");
        store.ReadCount.ShouldBe(1);
        printer.PrintCount.ShouldBe(1);
    }

    private static PrintSaleReceiptHandler CreateHandler(
        Role role,
        MemoryReceiptStore store,
        MemoryReceiptPrinter printer) =>
        new(store, printer, new AuthorizationService(new TestCurrentUser(role)), new TestCurrentUser(role));

    private static ReceiptLabels CreateLabels() =>
        new("Tel", "NIF", "STAT", "Ticket", "Vendeur", "Sous-total", "Remise", "TOTAL", "Rendu", "Réf");

    private sealed class TestCurrentUser(Role role, long id = 42) : ICurrentUser
    {
        public long Id { get; } = id;
        public Role Role { get; } = role;
        public bool MustChangePassword => false;
    }

    private sealed class MemoryReceiptStore : IReceiptStore
    {
        public int ReadCount { get; private set; }
        public long? LastSaleId { get; private set; }
        public long LastActorUserId { get; private set; }
        public bool LastIsOwner { get; private set; }
        public bool LastIsDuplicate { get; private set; }
        public int ReprintCount { get; private set; }

        public ReceiptPrintData Data { get; init; } = CreateData();

        public static ReceiptPrintData CreateData() => new(
            new ReceiptSaleData(
                new ReceiptShopData("Boutique U", null, null, null, null),
                "T-2026-000017",
                new DateOnly(2026, 11, 6),
                new TimeOnly(9, 0),
                "Vendeur",
                25_000,
                0,
                25_000,
                [new ReceiptLineData("Produit", 1, 25_000, 25_000)],
                [new ReceiptPaymentData("Espèces", 25_000, true, 25_000, 0, null)],
                null),
            new PrinterSettings("Thermal-80", 42, 19, 858));

        public Task<ReceiptPrintData?> GetAsync(
            long saleId,
            long actorUserId,
            bool isOwner,
            CancellationToken cancellationToken,
            bool isDuplicate = false)
        {
            ReadCount++;
            LastSaleId = saleId;
            LastActorUserId = actorUserId;
            LastIsOwner = isOwner;
            LastIsDuplicate = isDuplicate;
            return Task.FromResult<ReceiptPrintData?>(Data);
        }

        public Task RecordReprintAsync(
            long saleId,
            long actorUserId,
            CancellationToken cancellationToken)
        {
            ReprintCount++;
            return Task.CompletedTask;
        }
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
