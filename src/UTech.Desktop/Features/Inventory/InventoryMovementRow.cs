namespace UTech.Desktop.Features.Inventory;

public sealed record InventoryMovementRow(
    DateOnly BusinessDate,
    string TypeLabel,
    int QuantityDelta,
    long? UnitCostAr,
    string? Reason,
    string Username);
