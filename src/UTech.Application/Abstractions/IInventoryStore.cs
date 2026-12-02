using UTech.Application.Features.Inventory;

namespace UTech.Application.Abstractions;

public interface IInventoryStore
{
    public Task<PagedInventory> GetInventoryAsync(
        InventoryQuery query,
        CancellationToken cancellationToken);

    public Task<StockValuation> GetValuationAsync(CancellationToken cancellationToken);

    public Task<PagedStockMovements> GetMovementHistoryAsync(
        StockMovementQuery query,
        CancellationToken cancellationToken);

    public Task<StockMovementSaveOutcome> RecordMovementAsync(
        RecordStockMovementCommand command,
        long actorUserId,
        DateTime createdAtUtc,
        DateOnly businessDate,
        CancellationToken cancellationToken);
}
