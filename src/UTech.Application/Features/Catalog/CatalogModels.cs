using UTech.Domain.Catalog;

namespace UTech.Application.Features.Catalog;

public sealed record CatalogCategoryOption(long Id, string Code, string Name, long SizeScaleId);

public sealed record CatalogColorOption(long Id, string Code, string Name);

public sealed record CatalogSizeOption(long Id, long SizeScaleId, string Code, string Label, int SortOrder);

public sealed record CatalogOptions(
    IReadOnlyList<CatalogCategoryOption> Categories,
    IReadOnlyList<CatalogColorOption> Colors,
    IReadOnlyList<CatalogSizeOption> Sizes);

public sealed record ProductListQuery(
    string? SearchText = null,
    long? CategoryId = null,
    ProductGender? Gender = null,
    long? ColorId = null,
    long? SizeId = null,
    bool LowStockOnly = false,
    int PageIndex = 0,
    int PageSize = 20);

public sealed record CatalogProductListItem(
    long Id,
    string Code,
    string Name,
    string CategoryName,
    ProductGender Gender,
    long SalePriceAr,
    long? CostPriceAr,
    string? ImagePath,
    string? ThumbnailPath,
    int VariantCount,
    int QuantityOnHand,
    bool HasLowStockVariant,
    long WholesalePriceAr);

public sealed record PagedCatalogProducts(
    IReadOnlyList<CatalogProductListItem> Items,
    int TotalCount,
    int PageIndex,
    int PageSize)
{
    public int PageCount => (int)(((long)TotalCount + PageSize - 1) / PageSize);
}

public sealed record ProductVariantRequest(long ColorId, long SizeId, long? PriceOverrideAr);

public sealed record CreateProductCommand(
    string Name,
    string? Description,
    long CategoryId,
    ProductGender Gender,
    long SalePriceAr,
    long? CostPriceAr,
    IReadOnlyList<ProductVariantRequest> Variants,
    ProductImageFiles? Images = null,
    long? WholesalePriceAr = null);

public sealed record ProductImageFiles(string ImagePath, string ThumbnailPath);

public sealed record CreatedVariantSummary(string Sku, string Barcode, long ColorId, long SizeId);

public sealed record CatalogVariantItem(
    long Id,
    string ColorName,
    string SizeLabel,
    string Sku,
    string Barcode,
    int QuantityOnHand,
    bool IsActive,
    long UnitPriceAr,
    long WholesaleUnitPriceAr)
{
    public string DisplayName => $"{ColorName} · {SizeLabel}";
}

public enum CatalogLifecycleOutcome
{
    Succeeded,
    NotFound,
    AlreadyInactive
}

public sealed record CreatedProductSummary(
    long Id,
    string Code,
    string Name,
    IReadOnlyList<CreatedVariantSummary> Variants);

public enum CatalogSaveOutcome
{
    Succeeded,
    InvalidCategory,
    InvalidColor,
    InvalidSize,
    DuplicateVariant,
    SequenceExhausted
}

public sealed record CatalogCreationResult(
    CatalogSaveOutcome Outcome,
    CreatedProductSummary? Product);
