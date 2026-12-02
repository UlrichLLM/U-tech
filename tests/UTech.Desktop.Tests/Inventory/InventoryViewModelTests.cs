using UTech.Application.Abstractions;
using UTech.Application.Authorization;
using UTech.Application.Features.Inventory;
using UTech.Desktop.Features.Inventory;
using UTech.Desktop.Resources;
using UTech.Domain.Identity;

namespace UTech.Desktop.Tests.Inventory;

public sealed class InventoryViewModelTests
{
    [Fact]
    public async Task ReceiveAndAdjustStock_RefreshesBalanceAndLocalizedMovementHistory()
    {
        var store = new MemoryInventoryStore();
        var user = new TestCurrentUser();
        var viewModel = new InventoryViewModel(new InventoryHandler(
            store,
            new AuthorizationService(user),
            user,
            new TestClock()));
        await viewModel.InitializeAsync(TestContext.Current.CancellationToken);

        viewModel.Quantity = 5;
        await viewModel.ReceiveStockCommand.ExecuteAsync(null);

        Assert.Equal(5, viewModel.Variants.Single().QuantityOnHand);
        Assert.Equal(5_000, viewModel.StockValuationAr);
        Assert.Equal(5, viewModel.StockValuationQuantity);
        Assert.Single(viewModel.Movements);
        Assert.Equal(Strings.InventoryTypeReceipt, viewModel.Movements[0].TypeLabel);

        viewModel.Quantity = -2;
        viewModel.Reason = "Correction inventaire";
        await viewModel.AdjustStockCommand.ExecuteAsync(null);

        Assert.Equal(3, viewModel.Variants.Single().QuantityOnHand);
        Assert.Equal(3_000, viewModel.StockValuationAr);
        Assert.Equal(2, viewModel.Movements.Count);
        Assert.Equal(Strings.InventoryTypeAdjustment, viewModel.Movements[0].TypeLabel);
        Assert.Equal("Correction inventaire", viewModel.Movements[0].Reason);
        Assert.True(viewModel.SuccessMessage.Contains("-2", StringComparison.Ordinal));
    }

    [Fact]
    public async Task Clear_RemovesInventoryAndHistoryFromSession()
    {
        var store = new MemoryInventoryStore();
        var user = new TestCurrentUser();
        var viewModel = new InventoryViewModel(new InventoryHandler(
            store,
            new AuthorizationService(user),
            user,
            new TestClock()));
        await viewModel.InitializeAsync(TestContext.Current.CancellationToken);

        viewModel.Clear();

        Assert.Empty(viewModel.Variants);
        Assert.Empty(viewModel.Movements);
        Assert.Null(viewModel.SelectedVariant);
        Assert.Empty(viewModel.ErrorMessage);
    }

    private sealed class MemoryInventoryStore : IInventoryStore
    {
        private readonly List<StockMovementItem> _movements = [];
        private int _quantity;

        public Task<PagedInventory> GetInventoryAsync(
            InventoryQuery query,
            CancellationToken cancellationToken) =>
            Task.FromResult(new PagedInventory(
                [
                    new InventoryVariantItem(
                        1,
                        "TSH-0001",
                        "T-shirt coton",
                        "Noir",
                        "S",
                        "TSH-0001-NOI-S",
                        _quantity,
                        2,
                        _quantity <= 2)
                ],
                1,
                query.PageIndex,
                query.PageSize));

        public Task<StockValuation> GetValuationAsync(CancellationToken cancellationToken) =>
            Task.FromResult(new StockValuation(_quantity, _quantity * 1_000, 1, 0));

        public Task<PagedStockMovements> GetMovementHistoryAsync(
            StockMovementQuery query,
            CancellationToken cancellationToken)
        {
            var history = _movements
                .OrderByDescending(movement => movement.CreatedAtUtc)
                .ThenByDescending(movement => movement.Id)
                .ToArray();
            return Task.FromResult(new PagedStockMovements(
                history,
                history.Length,
                query.PageIndex,
                query.PageSize));
        }

        public Task<StockMovementSaveOutcome> RecordMovementAsync(
            RecordStockMovementCommand command,
            long actorUserId,
            DateTime createdAtUtc,
            DateOnly businessDate,
            CancellationToken cancellationToken)
        {
            _quantity += command.QuantityDelta;
            _movements.Add(new StockMovementItem(
                _movements.Count + 1,
                command.Type,
                command.QuantityDelta,
                command.UnitCostAr,
                command.Reason,
                actorUserId,
                "owner",
                createdAtUtc,
                businessDate));
            return Task.FromResult(StockMovementSaveOutcome.Succeeded);
        }
    }

    private sealed class TestCurrentUser : ICurrentUser
    {
        public long Id => 42;

        public Role Role => Role.Owner;

        public bool MustChangePassword => false;
    }

    private sealed class TestClock : IBusinessClock
    {
        public DateTime UtcNow { get; } = new(2026, 11, 3, 8, 0, 0, DateTimeKind.Utc);

        public DateOnly Today => new(2026, 11, 3);

        public DateOnly ToBusinessDate(DateTime utc) => DateOnly.FromDateTime(utc);
    }
}
