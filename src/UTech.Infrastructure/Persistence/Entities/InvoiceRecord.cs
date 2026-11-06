namespace UTech.Infrastructure.Persistence.Entities;

public sealed class InvoiceRecord
{
    public long Id { get; set; }

    public long SaleId { get; set; }

    public required string Number { get; set; }

    public DateTime IssuedAtUtc { get; set; }

    public DateOnly BusinessDate { get; set; }

    public required string CustomerName { get; set; }

    public string? CustomerNif { get; set; }

    public string? CustomerAddress { get; set; }

    public required string ShopName { get; set; }

    public string? ShopAddress { get; set; }

    public string? ShopPhone { get; set; }

    public string? ShopNif { get; set; }

    public string? ShopStat { get; set; }

    public byte[]? ShopLogoBytes { get; set; }

    public long SubtotalAr { get; set; }

    public long DiscountAr { get; set; }

    public long TotalAr { get; set; }
}
