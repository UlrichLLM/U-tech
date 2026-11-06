namespace UTech.Application.Features.Sales;

public sealed record ReceiptDocument(int Columns, IReadOnlyList<ReceiptBlock> Blocks);

public abstract record ReceiptBlock;

public sealed record ReceiptTextBlock(
    string Text,
    ReceiptTextAlignment Alignment = ReceiptTextAlignment.Left,
    ReceiptTextStyle Style = ReceiptTextStyle.Normal) : ReceiptBlock;

public sealed record ReceiptColumnsBlock(string Left, string Right, ReceiptTextStyle Style = ReceiptTextStyle.Normal)
    : ReceiptBlock;

public sealed record ReceiptSeparatorBlock : ReceiptBlock;

public sealed record ReceiptBarcodeBlock(string Ean13) : ReceiptBlock;

public sealed record ReceiptCutBlock : ReceiptBlock;

public enum ReceiptTextAlignment
{
    Left,
    Center,
    Right
}

public enum ReceiptTextStyle
{
    Normal,
    Emphasis
}

public sealed record ReceiptShopData(
    string Name,
    string? Address,
    string? Phone,
    string? Nif,
    string? Stat);

public sealed record ReceiptLineData(
    string Description,
    int Quantity,
    long UnitPriceAr,
    long TotalAr,
    SalePriceTier PriceTier = SalePriceTier.Retail);

public sealed record ReceiptPaymentData(
    string PaymentMethodName,
    long AmountAr,
    bool IsCash,
    long? TenderedAr,
    long ChangeAr,
    string? Reference);

public sealed record ReceiptSaleData(
    ReceiptShopData Shop,
    string TicketNumber,
    DateOnly BusinessDate,
    TimeOnly BusinessTime,
    string SellerName,
    long SubtotalAr,
    long DiscountAr,
    long TotalAr,
    IReadOnlyList<ReceiptLineData> Lines,
    IReadOnlyList<ReceiptPaymentData> Payments,
    string? Footer,
    string? DiscountDescription = null,
    bool IsDuplicate = false,
    bool IsCancelled = false);

public sealed record ReceiptLabels(
    string Telephone,
    string Nif,
    string Stat,
    string Ticket,
    string Seller,
    string Subtotal,
    string Discount,
    string Total,
    string Change,
    string Reference);
