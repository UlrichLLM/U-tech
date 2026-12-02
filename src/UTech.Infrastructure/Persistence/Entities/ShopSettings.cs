namespace UTech.Infrastructure.Persistence.Entities;

public sealed class ShopSettings
{
    public int Id { get; set; }

    public required string ShopName { get; set; }

    public required string Currency { get; set; }

    public string? Address { get; set; }

    public string? Phone { get; set; }

    public string? Nif { get; set; }

    public string? Stat { get; set; }

    public string? TicketFooter { get; set; }

    public byte[]? InvoiceLogoBytes { get; set; }

    public int ReceiptColumns { get; set; }

    public string? PrinterName { get; set; }

    public int PrinterEscPosCodePageIndex { get; set; }

    public int PrinterDotNetCodePage { get; set; }

    public bool AllowNegativeStock { get; set; }

    public int MaxSellerDiscountBp { get; set; }

    public int LowStockDefault { get; set; }

    public bool TaxEnabled { get; set; }

    public int TaxRateBp { get; set; }
}
