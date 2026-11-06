namespace UTech.Infrastructure.Persistence.Entities;

public sealed class SaleLineRecord
{
    public long Id { get; set; }

    public long SaleId { get; set; }

    public long VariantId { get; set; }

    public required string SkuSnapshot { get; set; }

    public required string DescriptionSnapshot { get; set; }

    public int Quantity { get; set; }

    public long UnitPriceAr { get; set; }

    public required string PriceTier { get; set; }

    public long LineDiscountAr { get; set; }

    public long LineTotalAr { get; set; }

    public long? UnitCostSnapshotAr { get; set; }
}
