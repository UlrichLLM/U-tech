using UTech.Domain.Inventory;

namespace UTech.Application.Features.Inventory;

public sealed record InventoryQuery(
    bool LowStockOnly = false,
    int PageIndex = 0,
    int PageSize = 50);

public sealed record InventoryVariantItem(
    long VariantId,
    string ProductCode,
    string ProductName,
    string ColorName,
    string SizeLabel,
    string Sku,
    int QuantityOnHand,
    int ReorderLevel,
    bool IsLowStock);

public sealed record StockValuation(
    long TotalQuantity,
    long TotalCostAr,
    int CostedVariants,
    int UncostedVariants);

public sealed record PagedInventory(
    IReadOnlyList<InventoryVariantItem> Items,
    int TotalCount,
    int PageIndex,
    int PageSize)
{
    public int PageCount => (int)(((long)TotalCount + PageSize - 1) / PageSize);
}

public sealed record StockMovementQuery(
    long VariantId,
    int PageIndex = 0,
    int PageSize = 50);

public sealed record StockMovementItem(
    long Id,
    StockMovementType Type,
    int QuantityDelta,
    long? UnitCostAr,
    string? Reason,
    long UserId,
    string Username,
    DateTime CreatedAtUtc,
    DateOnly BusinessDate);

public sealed record PagedStockMovements(
    IReadOnlyList<StockMovementItem> Items,
    int TotalCount,
    int PageIndex,
    int PageSize);

public sealed record RecordStockMovementCommand(
    long VariantId,
    StockMovementType Type,
    int QuantityDelta,
    long? UnitCostAr,
    string? Reason);

public enum StockMovementSaveOutcome
{
    Succeeded,
    VariantNotFound,
    InsufficientStock
}
