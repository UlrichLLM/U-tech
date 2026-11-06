namespace UTech.Infrastructure.Persistence.Entities;

public sealed class InvoiceLineRecord
{
    public long Id { get; set; }

    public long InvoiceId { get; set; }

    public required string Description { get; set; }

    public int Quantity { get; set; }

    public long UnitPriceAr { get; set; }

    public long DiscountAr { get; set; }

    public long TotalAr { get; set; }

    public bool IsWholesale { get; set; }
}
