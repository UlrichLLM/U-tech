using UTech.Domain.Common;

namespace UTech.Domain.Catalog;

public sealed class ProductVariant : Entity
{
    private ProductVariant()
    {
    }

    public long ProductId { get; private set; }

    public Product Product { get; private set; } = null!;

    public long ColorId { get; private set; }

    public long SizeId { get; private set; }

    public Sku Sku { get; private set; } = null!;

    public InternalBarcode Barcode { get; private set; } = null!;

    public Money? PriceOverride { get; private set; }

    public int QuantityOnHand { get; private set; }

    public int ReorderLevel { get; private set; }

    public bool IsActive { get; private set; }

    public void Deactivate() => IsActive = false;

    internal Result ApplyStockDelta(int quantityDelta, bool allowNegativeStock)
    {
        var newQuantity = (long)QuantityOnHand + quantityDelta;
        if (newQuantity is < int.MinValue or > int.MaxValue
            || (!allowNegativeStock && newQuantity < 0))
        {
            return Result.Failure(new Error(
                "Inventory.StockMovement.InsufficientStock",
                "Le stock ne peut pas devenir négatif ou dépasser la limite autorisée."));
        }

        QuantityOnHand = (int)newQuantity;
        return Result.Success();
    }

    public static Result<ProductVariant> Create(
        Product product,
        long productSizeScaleId,
        long colorId,
        long sizeId,
        long sizeSizeScaleId,
        Sku sku,
        InternalBarcode barcode,
        long? priceOverrideAr,
        int reorderLevel)
    {
        ArgumentNullException.ThrowIfNull(product);
        ArgumentNullException.ThrowIfNull(sku);
        ArgumentNullException.ThrowIfNull(barcode);

        if (colorId <= 0 || sizeId <= 0)
        {
            return Result<ProductVariant>.Failure(new Error(
                "Catalog.ProductVariant.InvalidReference",
                "La couleur et la taille doivent être sélectionnées."));
        }

        if (sizeSizeScaleId <= 0)
        {
            return Result<ProductVariant>.Failure(new Error(
                "Catalog.ProductVariant.InvalidSizeScale",
                "Le référentiel de tailles est invalide."));
        }

        if (productSizeScaleId <= 0 || sizeSizeScaleId != productSizeScaleId)
        {
            return Result<ProductVariant>.Failure(new Error(
                "Catalog.ProductVariant.SizeNotInCategoryScale",
                "La taille ne correspond pas au référentiel de la catégorie."));
        }

        if (priceOverrideAr is < 0)
        {
            return Result<ProductVariant>.Failure(new Error(
                "Catalog.ProductVariant.InvalidPriceOverride",
                "Le prix de la variante ne peut pas être négatif."));
        }

        if (reorderLevel < 0)
        {
            return Result<ProductVariant>.Failure(new Error(
                "Catalog.ProductVariant.InvalidReorderLevel",
                "Le seuil de réapprovisionnement ne peut pas être négatif."));
        }

        return Result<ProductVariant>.Success(new ProductVariant
        {
            Product = product,
            ColorId = colorId,
            SizeId = sizeId,
            Sku = sku,
            Barcode = barcode,
            PriceOverride = priceOverrideAr is { } amount
                ? Money.FromAriary(amount)
                : null,
            QuantityOnHand = 0,
            ReorderLevel = reorderLevel,
            IsActive = true
        });
    }
}
