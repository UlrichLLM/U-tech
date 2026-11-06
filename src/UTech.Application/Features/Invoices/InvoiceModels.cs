namespace UTech.Application.Features.Invoices;

public sealed record InvoiceCustomerDetails(string Name, string? Nif, string? Address);

public sealed record InvoiceLine(
    string Description,
    int Quantity,
    long UnitPriceAr,
    long DiscountAr,
    long TotalAr,
    bool IsWholesale);

public sealed record InvoicePayment(string Method, long AmountAr);

public sealed record InvoiceData(
    long Id,
    long SaleId,
    string Number,
    DateOnly IssuedDate,
    string CustomerName,
    string? CustomerNif,
    string? CustomerAddress,
    string ShopName,
    string? ShopAddress,
    string? ShopPhone,
    string? ShopNif,
    string? ShopStat,
    long SubtotalAr,
    long DiscountAr,
    long TotalAr,
    bool IsCancelled,
    IReadOnlyList<InvoiceLine> Lines,
    IReadOnlyList<InvoicePayment> Payments,
    byte[]? ShopLogoBytes = null);

public sealed record InvoiceDocument(InvoiceData Invoice, string TotalInWords);

public sealed record InvoicePdfFile(InvoiceData Invoice, byte[] Content);
