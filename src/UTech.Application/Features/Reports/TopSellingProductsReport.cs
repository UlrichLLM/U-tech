using UTech.Domain.Catalog;
using UTech.Domain.Reporting;

namespace UTech.Application.Features.Reports;

public sealed record SalesReportCategory(long Id, string Name);

public sealed record TopSellingProductsQuery(
    ReportingDateRange Period,
    long? CategoryId,
    ProductGender? Gender,
    bool GroupByVariant,
    TopSellingProductsSort Sort)
{
    public const int MaximumResultCount = 10;
}

public sealed record TopSellingProduct(
    string ProductName,
    string CategoryName,
    ProductGender Gender,
    string? VariantName,
    long Quantity,
    long RevenueAr);

public enum TopSellingProductsSort
{
    Quantity,
    Revenue
}
