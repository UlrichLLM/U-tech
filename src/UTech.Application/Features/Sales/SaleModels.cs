using UTech.Domain.Sales;

namespace UTech.Application.Features.Sales;

public sealed record SaleCartLine(
    long VariantId,
    int Quantity,
    int DiscountBasisPoints,
    long DiscountAmountAr);

public sealed record SalePayment(
    long PaymentMethodId,
    long AmountAr,
    long? TenderedAr,
    string? Reference);

public sealed record PaymentMethodOption(
    long Id,
    string Code,
    string Name,
    bool IsCash,
    bool RequiresReference,
    bool IsActive);

public sealed record CompleteSaleCommand(
    IReadOnlyList<SaleCartLine> Lines,
    int GlobalDiscountBasisPoints,
    long GlobalDiscountAmountAr,
    IReadOnlyList<SalePayment> Payments);

public sealed record SaleVariantSnapshot(
    long Id,
    bool IsActive,
    bool ProductIsActive,
    string Sku,
    string Description,
    string ProductName,
    string VariantName,
    int QuantityOnHand,
    long RetailPriceAr,
    long WholesalePriceAr,
    long? PriceOverrideAr,
    long? UnitCostSnapshotAr,
    long ProductId = 0);

public sealed record SalePaymentMethodSnapshot(
    long Id,
    bool IsCash,
    bool RequiresReference,
    bool IsActive);

public sealed record CheckoutSnapshot(
    long? OpenCashSessionId,
    DateOnly? OpenCashSessionBusinessDate,
    bool AllowNegativeStock,
    IReadOnlyList<SaleVariantSnapshot> Variants,
    IReadOnlyList<SalePaymentMethodSnapshot> PaymentMethods);

public sealed record SaleLineCommit(
    long VariantId,
    int Quantity,
    int DiscountBasisPoints,
    long DiscountAmountAr,
    string SkuSnapshot,
    string DescriptionSnapshot,
    long UnitPriceAr,
    long LineDiscountAr,
    long LineTotalAr,
    long? UnitCostSnapshotAr,
    SalePriceTier PriceTier = SalePriceTier.Retail);

public enum SalePriceTier
{
    Retail,
    Wholesale
}

public sealed record CompleteSaleCommit(
    long CashSessionId,
    long ActorUserId,
    DateTime CreatedAtUtc,
    DateOnly BusinessDate,
    IReadOnlyList<SaleLineCommit> Lines,
    IReadOnlyList<AllocatedPayment> Payments,
    int GlobalDiscountBasisPoints,
    long GlobalDiscountAmountAr,
    long SubtotalAr,
    long DiscountAr,
    long TotalAr);

public sealed record CompletedSale(long Id, string TicketNumber, long TotalAr);

public enum CompleteSaleSaveOutcome
{
    Succeeded,
    CashSessionClosed,
    VariantUnavailable,
    InsufficientStock,
    CatalogChanged,
    PaymentMethodUnavailable
}

public sealed record SalesHistoryQuery(
    string? TicketNumber,
    DateOnly? FromDate,
    DateOnly? ToDate,
    long? SoldByUserId,
    int PageIndex,
    int PageSize);

public sealed record SaleHistoryItem(
    long Id,
    string TicketNumber,
    DateOnly BusinessDate,
    DateTime CreatedAtUtc,
    string SellerName,
    long TotalAr,
    string Status);

public sealed record SaleHistoryLine(
    string SkuSnapshot,
    string DescriptionSnapshot,
    int Quantity,
    long UnitPriceAr,
    long LineDiscountAr,
    long LineTotalAr);

public sealed record SaleHistoryPayment(
    string PaymentMethodName,
    long AmountAr,
    long? TenderedAr,
    long ChangeAr,
    string? Reference);

public sealed record SaleHistoryDetail(
    long Id,
    string TicketNumber,
    DateOnly BusinessDate,
    DateTime CreatedAtUtc,
    string SellerName,
    long SubtotalAr,
    long DiscountAr,
    long TotalAr,
    string Status,
    IReadOnlyList<SaleHistoryLine> Lines,
    IReadOnlyList<SaleHistoryPayment> Payments);

public sealed record PagedSalesHistory(
    IReadOnlyList<SaleHistoryItem> Items,
    int TotalCount,
    int PageIndex,
    int PageSize);

public enum SaleCancellationOutcome
{
    Succeeded,
    SaleNotFound,
    AlreadyCancelled,
    CashSessionRequired,
    RefundMethodUnavailable
}

public sealed record SaleCancellationCommand(
    long SaleId,
    string Reason,
    long RefundPaymentMethodId);
