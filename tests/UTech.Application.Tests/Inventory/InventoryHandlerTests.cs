using Shouldly;
using UTech.Application.Abstractions;
using UTech.Application.Authorization;
using UTech.Application.Features.Inventory;
using UTech.Domain.Identity;
using UTech.Domain.Inventory;

namespace UTech.Application.Tests.Inventory;

public sealed class InventoryHandlerTests
{
    [Fact]
    public async Task ListAsync_WhenSellerRequestsInventory_IsForbiddenWithoutStoreRead()
    {
        var store = new MemoryInventoryStore();
        var handler = CreateHandler(store, Role.Seller);

        var result = await handler.ListAsync(
            new InventoryQuery(),
            TestContext.Current.CancellationToken);

        result.IsSuccess.ShouldBeFalse();
        result.Error.Code.ShouldBe("Auth.Forbidden");
        store.InventoryReadCount.ShouldBe(0);
    }

    [Fact]
    public async Task AdjustAsync_RequiresReasonAndDoesNotPersistInvalidCommand()
    {
        var store = new MemoryInventoryStore();
        var handler = CreateHandler(store, Role.Owner);

        var result = await handler.AdjustAsync(
            1,
            -1,
            "  non  ",
            TestContext.Current.CancellationToken);

        result.IsSuccess.ShouldBeFalse();
        result.Error.Code.ShouldBe("Inventory.StockMovement.Invalid");
        store.RecordCount.ShouldBe(0);
    }

    [Fact]
    public async Task ReceiveAsync_ValidatesAndNormalizesReceiptFields()
    {
        var store = new MemoryInventoryStore();
        var handler = CreateHandler(store, Role.Owner);

        var result = await handler.ReceiveAsync(
            1,
            5,
            12_000,
            "  Réception fournisseur  ",
            TestContext.Current.CancellationToken);

        result.IsSuccess.ShouldBeTrue();
        store.LastCommand.ShouldBe(new RecordStockMovementCommand(
            1,
            StockMovementType.Receipt,
            5,
            12_000,
            "Réception fournisseur"));
        store.LastUserId.ShouldBe(42);
    }

    [Fact]
    public async Task GetValuationAsync_WhenSellerRequests_IsForbiddenWithoutStoreRead()
    {
        var store = new MemoryInventoryStore();
        var handler = CreateHandler(store, Role.Seller);

        var result = await handler.GetValuationAsync(
            TestContext.Current.CancellationToken);

        result.IsSuccess.ShouldBeFalse();
        result.Error.Code.ShouldBe("Auth.Forbidden");
        store.ValuationReadCount.ShouldBe(0);
    }

    [Fact]
    public async Task GetValuationAsync_WhenOwnerRequests_ReturnsStoreValue()
    {
        var store = new MemoryInventoryStore();
        var handler = CreateHandler(store, Role.Owner);

        var result = await handler.GetValuationAsync(
            TestContext.Current.CancellationToken);

        result.IsSuccess.ShouldBeTrue();
        result.Value.ShouldBe(new StockValuation(3, 30_000, 1, 1));
        store.ValuationReadCount.ShouldBe(1);
    }

    private static InventoryHandler CreateHandler(MemoryInventoryStore store, Role role)
    {
        var user = new TestCurrentUser(role);
        return new InventoryHandler(
            store,
            new AuthorizationService(user),
            user,
            new TestClock());
    }

    private sealed class MemoryInventoryStore : IInventoryStore
    {
        public int InventoryReadCount { get; private set; }

        public int RecordCount { get; private set; }

        public int ValuationReadCount { get; private set; }

        public RecordStockMovementCommand? LastCommand { get; private set; }

        public long LastUserId { get; private set; }

        public Task<PagedInventory> GetInventoryAsync(
            InventoryQuery query,
            CancellationToken cancellationToken)
        {
            InventoryReadCount++;
            return Task.FromResult(new PagedInventory([], 0, query.PageIndex, query.PageSize));
        }

        public Task<StockValuation> GetValuationAsync(CancellationToken cancellationToken)
        {
            ValuationReadCount++;
            return Task.FromResult(new StockValuation(3, 30_000, 1, 1));
        }

        public Task<PagedStockMovements> GetMovementHistoryAsync(
            StockMovementQuery query,
            CancellationToken cancellationToken) =>
            Task.FromResult(new PagedStockMovements([], 0, query.PageIndex, query.PageSize));

        public Task<StockMovementSaveOutcome> RecordMovementAsync(
            RecordStockMovementCommand command,
            long actorUserId,
            DateTime createdAtUtc,
            DateOnly businessDate,
            CancellationToken cancellationToken)
        {
            RecordCount++;
            LastCommand = command;
            LastUserId = actorUserId;
            return Task.FromResult(StockMovementSaveOutcome.Succeeded);
        }
    }

    private sealed class TestCurrentUser(Role role) : ICurrentUser
    {
        public long Id => 42;

        public Role Role { get; } = role;

        public bool MustChangePassword => false;
    }

    private sealed class TestClock : IBusinessClock
    {
        public DateTime UtcNow { get; } = new(2026, 11, 3, 8, 0, 0, DateTimeKind.Utc);

        public DateOnly Today => new(2026, 11, 3);

        public DateOnly ToBusinessDate(DateTime utc) => DateOnly.FromDateTime(utc);
    }
}
