using Shouldly;
using UTech.Application.Abstractions;
using UTech.Application.Authorization;
using UTech.Application.Features.Printing;
using UTech.Application.Features.Sales;
using UTech.Domain.Common;
using UTech.Domain.Identity;

namespace UTech.Application.Tests.Printing;

public sealed class TestReceiptPrinterHandlerTests
{
    [Fact]
    public async Task Execute_WhenOwnerAuthorized_SendsTestDocumentToPrinter()
    {
        var printer = new MemoryReceiptPrinter();
        var handler = CreateHandler(printer, Role.Owner);
        var document = new ReceiptDocument(42, [new ReceiptTextBlock("test")]);
        var settings = new PrinterSettings("Thermal-80", 42, 19, 858);

        var result = await handler.ExecuteAsync(document, settings, TestContext.Current.CancellationToken);

        result.IsSuccess.ShouldBeTrue();
        printer.PrintCount.ShouldBe(1);
        printer.Document.ShouldBe(document);
    }

    [Fact]
    public async Task Execute_WhenSellerAttemptsPrint_IsForbiddenWithoutCallingPrinter()
    {
        var printer = new MemoryReceiptPrinter();
        var handler = CreateHandler(printer, Role.Seller);

        var result = await handler.ExecuteAsync(
            new ReceiptDocument(42, []),
            new PrinterSettings("Thermal-80", 42, 19, 858),
            TestContext.Current.CancellationToken);

        result.IsSuccess.ShouldBeFalse();
        result.Error.Code.ShouldBe("Auth.Forbidden");
        printer.PrintCount.ShouldBe(0);
    }

    [Fact]
    public async Task Execute_WhenSettingsAreInvalid_DoesNotCallPrinter()
    {
        var printer = new MemoryReceiptPrinter();
        var handler = CreateHandler(printer, Role.Owner);

        var result = await handler.ExecuteAsync(
            new ReceiptDocument(42, []),
            new PrinterSettings("Thermal-80", 65, 19, 858),
            TestContext.Current.CancellationToken);

        result.IsSuccess.ShouldBeFalse();
        result.Error.Code.ShouldBe("Printing.InvalidSettings");
        printer.PrintCount.ShouldBe(0);
    }

    private static TestReceiptPrinterHandler CreateHandler(MemoryReceiptPrinter printer, Role role) =>
        new(printer, new AuthorizationService(new TestCurrentUser(role)));

    private sealed class TestCurrentUser(Role role) : ICurrentUser
    {
        public long Id => 42;
        public Role Role { get; } = role;
        public bool MustChangePassword => false;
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
