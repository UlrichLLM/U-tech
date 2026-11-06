using Shouldly;
using UTech.Application.Abstractions;
using UTech.Application.Authorization;
using UTech.Application.Features.Invoices;
using UTech.Domain.Common;
using UTech.Domain.Identity;

namespace UTech.Application.Tests.Invoices;

public sealed class IssueInvoiceHandlerTests
{
    [Theory]
    [InlineData(Role.Owner)]
    [InlineData(Role.Seller)]
    public async Task Execute_WhenAuthorized_SanitizesCustomerAndRendersPdf(Role role)
    {
        var store = new MemoryInvoiceStore();
        var renderer = new MemoryInvoicePdfRenderer();
        var user = new TestCurrentUser(role);
        var result = await CreateHandler(store, renderer, user).ExecuteAsync(
            17,
            new InvoiceCustomerDetails("  Alice\u001B  Dupont  ", "  123\u0085 45 ", "  Rue\t Centrale  "),
            TestContext.Current.CancellationToken);

        result.IsSuccess.ShouldBeTrue();
        store.SaleId.ShouldBe(17);
        store.Customer.ShouldBe(new InvoiceCustomerDetails("Alice Dupont", "123 45", "Rue Centrale"));
        renderer.Document!.TotalInWords.ShouldBe("cent neuf mille deux cent cinquante Ariary");
        result.Value.Content.ShouldBe([1, 2, 3]);
    }

    [Fact]
    public async Task Execute_WhenCustomerNameIsMissing_DoesNotAccessStore()
    {
        var store = new MemoryInvoiceStore();
        var renderer = new MemoryInvoicePdfRenderer();
        var result = await CreateHandler(store, renderer, new TestCurrentUser(Role.Owner))
            .ExecuteAsync(
                17,
                new InvoiceCustomerDetails(" \u001B ", null, null),
                TestContext.Current.CancellationToken);

        result.IsSuccess.ShouldBeFalse();
        result.Error.Code.ShouldBe("Invoice.Customer.Invalid");
        store.ReadCount.ShouldBe(0);
        renderer.RenderCount.ShouldBe(0);
    }

    [Fact]
    public async Task Execute_WhenUnauthenticated_DoesNotAccessStore()
    {
        var store = new MemoryInvoiceStore();
        var renderer = new MemoryInvoicePdfRenderer();
        var result = await CreateHandler(store, renderer, new TestCurrentUser(Role.Seller, 0))
            .ExecuteAsync(
                17,
                new InvoiceCustomerDetails("Alice", null, null),
                TestContext.Current.CancellationToken);

        result.IsSuccess.ShouldBeFalse();
        result.Error.Code.ShouldBe("Auth.Forbidden");
        store.ReadCount.ShouldBe(0);
        renderer.RenderCount.ShouldBe(0);
    }

    [Fact]
    public async Task Execute_WhenPdfGenerationFails_ReturnsFrenchRetryableError()
    {
        var store = new MemoryInvoiceStore();
        var renderer = new MemoryInvoicePdfRenderer
        {
            Result = Result<byte[]>.Failure(new Error(
                "Invoice.Pdf.GenerationFailed",
                "Le PDF de la facture n'a pas pu être généré. Réessayez."))
        };
        var result = await CreateHandler(store, renderer, new TestCurrentUser(Role.Owner))
            .ExecuteAsync(
                17,
                new InvoiceCustomerDetails("Alice", null, null),
                TestContext.Current.CancellationToken);

        result.IsSuccess.ShouldBeFalse();
        result.Error.Message.ShouldContain("Réessayez");
        store.ReadCount.ShouldBe(1);
        renderer.RenderCount.ShouldBe(1);
    }

    private static IssueInvoiceHandler CreateHandler(
        MemoryInvoiceStore store,
        MemoryInvoicePdfRenderer renderer,
        TestCurrentUser user) =>
        new(store, renderer, new AuthorizationService(user), user, new FixedClock());

    private sealed class TestCurrentUser(Role role, long id = 42) : ICurrentUser
    {
        public long Id { get; } = id;
        public Role Role { get; } = role;
        public bool MustChangePassword => false;
    }

    private sealed class MemoryInvoiceStore : IInvoiceStore
    {
        public int ReadCount { get; private set; }
        public long SaleId { get; private set; }
        public InvoiceCustomerDetails? Customer { get; private set; }

        public Task<Result<InvoiceData>> CreateOrGetAsync(
            long saleId,
            InvoiceCustomerDetails customer,
            long actorUserId,
            bool isOwner,
            DateOnly businessDate,
            DateTime issuedAtUtc,
            CancellationToken cancellationToken)
        {
            ReadCount++;
            SaleId = saleId;
            Customer = customer;
            return Task.FromResult(Result<InvoiceData>.Success(new InvoiceData(
                1,
                saleId,
                "F-2026-00001",
                businessDate,
                customer.Name,
                customer.Nif,
                customer.Address,
                "Boutique test",
                null,
                null,
                null,
                null,
                109_250,
                0,
                109_250,
                false,
                [],
                [])));
        }
    }

    private sealed class MemoryInvoicePdfRenderer : IInvoicePdfRenderer
    {
        public int RenderCount { get; private set; }
        public InvoiceDocument? Document { get; private set; }
        public Result<byte[]> Result { get; init; } = Result<byte[]>.Success([1, 2, 3]);

        public Result<byte[]> Render(InvoiceDocument document)
        {
            RenderCount++;
            Document = document;
            return Result;
        }
    }

    private sealed class FixedClock : IBusinessClock
    {
        public DateTime UtcNow => new(2026, 11, 5, 8, 0, 0, DateTimeKind.Utc);
        public DateOnly Today => new(2026, 11, 5);
        public DateOnly ToBusinessDate(DateTime utc) => DateOnly.FromDateTime(utc);
    }
}
