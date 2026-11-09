namespace UTech.Desktop.Features.Reports;

public sealed record TopSellingProductRow(
    int Rank,
    string ProductName,
    string CategoryName,
    string GenderName,
    string VariantName,
    string QuantityText,
    string RevenueText);
