using UTech.Domain.Reporting;

namespace UTech.Application.Features.Reports;

public sealed record SalesAnalysisQuery(
    ReportingDateRange Period,
    DateOnly AsOfDate,
    int DeadStockDays = 60);

public sealed record SalesAnalysisReport(
    IReadOnlyList<SalesBreakdownItem> ByCategory,
    IReadOnlyList<SalesBreakdownItem> BySeller,
    IReadOnlyList<PaymentMethodSales> ByPaymentMethod,
    GrossMarginSummary GrossMargin,
    IReadOnlyList<DeadStockVariant> DeadStock);

public sealed record SalesBreakdownItem(
    string Name,
    long SaleCount,
    long Quantity,
    long RevenueAr);

public sealed record PaymentMethodSales(
    string PaymentMethodName,
    long PaymentCount,
    long AmountAr);

public sealed record GrossMarginSummary(
    long MarginAr,
    long CostedLineCount,
    long CostedQuantity,
    long UncostedLineCount,
    long UncostedQuantity);

public sealed record DeadStockVariant(
    string ProductName,
    string CategoryName,
    string VariantName,
    int QuantityOnHand,
    DateOnly? LastSoldOn,
    int? DaysWithoutSale);
