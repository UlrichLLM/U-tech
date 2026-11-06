using UTech.Domain.Catalog;
using UTech.Domain.Common;

namespace UTech.Domain.Inventory;

public sealed class StockMovement : Entity
{
    private StockMovement()
    {
    }

    public long VariantId { get; private set; }

    public StockMovementType Type { get; private set; }

    public int QuantityDelta { get; private set; }

    public long? UnitCostAr { get; private set; }

    public string? Reason { get; private set; }

    public string? ReferenceType { get; private set; }

    public long? ReferenceId { get; private set; }

    public long UserId { get; private set; }

    public DateTime CreatedAtUtc { get; private set; }

    public DateOnly BusinessDate { get; private set; }

    public static Result<StockMovement> Create(
        long variantId,
        StockMovementType type,
        int quantityDelta,
        long? unitCostAr,
        string? reason,
        string? referenceType,
        long? referenceId,
        long userId,
        DateTime createdAtUtc,
        DateOnly businessDate)
    {
        var normalizedReason = string.IsNullOrWhiteSpace(reason) ? null : reason.Trim();
        var normalizedReferenceType = string.IsNullOrWhiteSpace(referenceType)
            ? null
            : referenceType.Trim();

        if (variantId <= 0
            || userId <= 0
            || !Enum.IsDefined(type)
            || quantityDelta == 0
            || type is StockMovementType.Initial or StockMovementType.Receipt
                or StockMovementType.SaleCancellation or StockMovementType.Return
                && quantityDelta < 0
            || type == StockMovementType.Sale && quantityDelta > 0
            || unitCostAr is < 0
            || type == StockMovementType.Adjustment
                && (normalizedReason is null || normalizedReason.Length is < 5 or > 250)
            || normalizedReason?.Length > 250
            || normalizedReferenceType?.Length > 40
            || referenceId is <= 0
            || (normalizedReferenceType is null) != (referenceId is null)
            || createdAtUtc.Kind != DateTimeKind.Utc)
        {
            return Result<StockMovement>.Failure(new Error(
                "Inventory.StockMovement.Invalid",
                "Le mouvement de stock est invalide."));
        }

        return Result<StockMovement>.Success(new StockMovement
        {
            VariantId = variantId,
            Type = type,
            QuantityDelta = quantityDelta,
            UnitCostAr = unitCostAr,
            Reason = normalizedReason,
            ReferenceType = normalizedReferenceType,
            ReferenceId = referenceId,
            UserId = userId,
            CreatedAtUtc = createdAtUtc,
            BusinessDate = businessDate
        });
    }

    public Result ApplyTo(ProductVariant variant, bool allowNegativeStock)
    {
        ArgumentNullException.ThrowIfNull(variant);
        if (variant.Id != VariantId)
        {
            return Result.Failure(new Error(
                "Inventory.StockMovement.VariantMismatch",
                "Le mouvement ne correspond pas à cette variante."));
        }

        return variant.ApplyStockDelta(QuantityDelta, allowNegativeStock);
    }
}
