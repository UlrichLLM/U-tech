namespace UTech.Desktop.Features.Reports;

public sealed record DeadStockVariantRow(
    string ProductName,
    string CategoryName,
    string VariantName,
    string QuantityText,
    string LastSaleText,
    string DaysWithoutSaleText);
