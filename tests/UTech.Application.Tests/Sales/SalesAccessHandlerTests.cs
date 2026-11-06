using Shouldly;
using UTech.Application.Abstractions;
using UTech.Application.Authorization;
using UTech.Application.Features.Sales;
using UTech.Domain.Identity;

namespace UTech.Application.Tests.Sales;

public sealed class SalesAccessHandlerTests
{
    [Fact]
    public async Task Cancel_BR30SellerIsRefusedBeforeStoreAccess()
    {
        var store = new RecordingSalesStore();
        var handler = CreateCancellationHandler(store, Role.Seller);

        var result = await handler.ExecuteAsync(
            new SaleCancellationCommand(1, "Erreur de caisse", 1),
            TestContext.Current.CancellationToken);

        result.IsSuccess.ShouldBeFalse();
        result.Error.Code.ShouldBe("Auth.Forbidden");
        store.CancellationCount.ShouldBe(0);
    }

    [Fact]
    public async Task Cancel_BR31RequiresReasonBeforeStoreAccess()
    {
        var store = new RecordingSalesStore();
        var handler = CreateCancellationHandler(store, Role.Owner);

        var result = await handler.ExecuteAsync(
            new SaleCancellationCommand(1, "  abc ", 1),
            TestContext.Current.CancellationToken);

        result.IsSuccess.ShouldBeFalse();
        result.Error.Code.ShouldBe("Sales.Cancellation.InvalidReason");
        store.CancellationCount.ShouldBe(0);
    }

    [Fact]
    public async Task Cancel_BR30OwnerCanRequestCancellation()
    {
        var store = new RecordingSalesStore();
        var handler = CreateCancellationHandler(store, Role.Owner);

        var result = await handler.ExecuteAsync(
            new SaleCancellationCommand(12, "Erreur de saisie", 1),
            TestContext.Current.CancellationToken);

        result.IsSuccess.ShouldBeTrue();
        store.CancellationCount.ShouldBe(1);
        store.LastCancellation!.SaleId.ShouldBe(12);
        store.LastCancellation.Reason.ShouldBe("Erreur de saisie");
    }

    [Fact]
    public async Task History_BR30SellerIsRefusedBeforeStoreAccess()
    {
        var store = new RecordingSalesStore();
        var handler = CreateHistoryHandler(store, Role.Seller);

        var result = await handler.ListAsync(
            new SalesHistoryQuery("T-2026-000001", null, null, null, 0, 25),
            TestContext.Current.CancellationToken);

        result.IsSuccess.ShouldBeFalse();
        result.Error.Code.ShouldBe("Auth.Forbidden");
        store.HistoryReadCount.ShouldBe(0);
    }

    [Fact]
    public async Task HistoryDetail_BR30SellerIsRefusedBeforeStoreAccess()
    {
        var store = new RecordingSalesStore();
        var handler = CreateHistoryHandler(store, Role.Seller);

        var result = await handler.GetDetailAsync(1, TestContext.Current.CancellationToken);

        result.IsSuccess.ShouldBeFalse();
        result.Error.Code.ShouldBe("Auth.Forbidden");
        store.DetailReadCount.ShouldBe(0);
    }

    [Fact]
    public async Task History_BR30OwnerCanApplyDocumentedFilters()
    {
        var store = new RecordingSalesStore();
        var handler = CreateHistoryHandler(store, Role.Owner);
        var query = new SalesHistoryQuery("T-2026-000001", new DateOnly(2026, 11, 1),
            new DateOnly(2026, 11, 30), 8, 0, 25);

        var result = await handler.ListAsync(query, TestContext.Current.CancellationToken);

        result.IsSuccess.ShouldBeTrue();
        store.LastHistoryQuery.ShouldBe(query);
        store.HistoryReadCount.ShouldBe(1);
    }

    private static CancelSaleHandler CreateCancellationHandler(RecordingSalesStore store, Role role)
    {
        var user = new TestCurrentUser(role);
        return new CancelSaleHandler(store, new AuthorizationService(user), user, new FixedClock());
    }

    private static SalesHistoryHandler CreateHistoryHandler(RecordingSalesStore store, Role role)
    {
        var user = new TestCurrentUser(role);
        return new SalesHistoryHandler(store, new AuthorizationService(user));
    }

    private sealed class RecordingSalesStore : ISalesStore
    {
        public int CancellationCount { get; private set; }

        public int HistoryReadCount { get; private set; }

        public int DetailReadCount { get; private set; }

        public SaleCancellationCommand? LastCancellation { get; private set; }

        public SalesHistoryQuery? LastHistoryQuery { get; private set; }

        public Task<IReadOnlyList<PaymentMethodOption>> GetActivePaymentMethodsAsync(
            CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<PaymentMethodOption>>([]);

        public Task<CheckoutSnapshot> GetCheckoutSnapshotAsync(
            IReadOnlyCollection<long> variantIds,
            IReadOnlyCollection<long> paymentMethodIds,
            CancellationToken cancellationToken) =>
            throw new NotSupportedException();

        public Task<(CompleteSaleSaveOutcome Outcome, CompletedSale? Sale)> CompleteSaleAsync(
            CompleteSaleCommit commit,
            CancellationToken cancellationToken) =>
            throw new NotSupportedException();

        public Task<SaleCancellationOutcome> CancelAsync(
            SaleCancellationCommand command,
            long actorUserId,
            DateTime cancelledAtUtc,
            DateOnly businessDate,
            CancellationToken cancellationToken)
        {
            CancellationCount++;
            LastCancellation = command;
            return Task.FromResult(SaleCancellationOutcome.Succeeded);
        }

        public Task<PagedSalesHistory> GetHistoryAsync(
            SalesHistoryQuery query,
            CancellationToken cancellationToken)
        {
            HistoryReadCount++;
            LastHistoryQuery = query;
            return Task.FromResult(new PagedSalesHistory([], 0, query.PageIndex, query.PageSize));
        }

        public Task<SaleHistoryDetail?> GetDetailAsync(long saleId, CancellationToken cancellationToken)
        {
            DetailReadCount++;
            return Task.FromResult<SaleHistoryDetail?>(null);
        }
    }

    private sealed class TestCurrentUser(Role role) : ICurrentUser
    {
        public long Id => 42;

        public Role Role { get; } = role;

        public bool MustChangePassword => false;
    }

    private sealed class FixedClock : IBusinessClock
    {
        public DateTime UtcNow => new(2026, 11, 5, 8, 0, 0, DateTimeKind.Utc);

        public DateOnly Today => new(2026, 11, 5);

        public DateOnly ToBusinessDate(DateTime utc) => DateOnly.FromDateTime(utc);
    }
}
