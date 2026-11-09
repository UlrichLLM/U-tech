using Microsoft.EntityFrameworkCore;
using UTech.Application.Abstractions;
using UTech.Application.Features.Reports;
using UTech.Domain.Reporting;

namespace UTech.Infrastructure.Persistence;

public sealed class EfSalesReportStore(UTechDbContext context) : ISalesReportStore
{
    public async Task<(SalesPeriodTotals Current, SalesPeriodTotals Previous)> GetCompletedSalesTotalsAsync(
        ReportingDateRange currentPeriod,
        ReportingDateRange previousPeriod,
        CancellationToken cancellationToken)
    {
        var totals = await context.Sales.AsNoTracking()
            .Where(sale => sale.Status == "Completed"
                && ((sale.BusinessDate >= currentPeriod.StartDate
                        && sale.BusinessDate <= currentPeriod.EndDate)
                    || (sale.BusinessDate >= previousPeriod.StartDate
                        && sale.BusinessDate <= previousPeriod.EndDate)))
            .GroupBy(sale => sale.BusinessDate >= currentPeriod.StartDate
                && sale.BusinessDate <= currentPeriod.EndDate)
            .Select(group => new
            {
                IsCurrent = group.Key,
                RevenueAr = group.Sum(sale => sale.TotalAr),
                SaleCount = group.LongCount()
            })
            .ToArrayAsync(cancellationToken);

        var current = totals.SingleOrDefault(item => item.IsCurrent);
        var previous = totals.SingleOrDefault(item => !item.IsCurrent);
        return (
            new SalesPeriodTotals(current?.RevenueAr ?? 0, current?.SaleCount ?? 0),
            new SalesPeriodTotals(previous?.RevenueAr ?? 0, previous?.SaleCount ?? 0));
    }

    public async Task<IReadOnlyList<SalesReportCategory>> GetSalesReportCategoriesAsync(
        CancellationToken cancellationToken) =>
        await context.Categories.AsNoTracking()
            .Where(category => category.IsActive)
            .OrderBy(category => category.SortOrder)
            .ThenBy(category => category.Name)
            .Select(category => new SalesReportCategory(category.Id, category.Name))
            .ToArrayAsync(cancellationToken);

    public async Task<IReadOnlyList<TopSellingProduct>> GetTopSellingProductsAsync(
        TopSellingProductsQuery query,
        CancellationToken cancellationToken)
    {
        var salesLines =
            from line in context.SaleLines.AsNoTracking()
            join sale in context.Sales.AsNoTracking() on line.SaleId equals sale.Id
            join variant in context.ProductVariants.AsNoTracking() on line.VariantId equals variant.Id
            join product in context.Products.AsNoTracking() on variant.ProductId equals product.Id
            join category in context.Categories.AsNoTracking() on product.CategoryId equals category.Id
            join color in context.Colors.AsNoTracking() on variant.ColorId equals color.Id
            join size in context.Sizes.AsNoTracking() on variant.SizeId equals size.Id
            where sale.Status == "Completed"
                && sale.BusinessDate >= query.Period.StartDate
                && sale.BusinessDate <= query.Period.EndDate
                && (query.CategoryId == null || product.CategoryId == query.CategoryId)
                && (query.Gender == null || product.Gender == query.Gender)
            select new
            {
                ProductId = product.Id,
                ProductName = product.Name,
                CategoryName = category.Name,
                product.Gender,
                VariantId = variant.Id,
                VariantName = color.Name + " · " + size.Label,
                Quantity = (long)line.Quantity,
                line.LineTotalAr
            };

        var grouped = salesLines
            .GroupBy(line => new
            {
                line.ProductId,
                line.ProductName,
                line.CategoryName,
                line.Gender,
                VariantId = query.GroupByVariant ? line.VariantId : 0,
                VariantName = query.GroupByVariant ? line.VariantName : null
            })
            .Select(group => new
            {
                group.Key.ProductName,
                group.Key.CategoryName,
                group.Key.Gender,
                group.Key.VariantName,
                Quantity = group.Sum(line => line.Quantity),
                RevenueAr = group.Sum(line => line.LineTotalAr)
            });

        var ranked = query.Sort switch
        {
            TopSellingProductsSort.Quantity => grouped
                .OrderByDescending(product => product.Quantity)
                .ThenByDescending(product => product.RevenueAr)
                .ThenBy(product => product.ProductName)
                .ThenBy(product => product.VariantName),
            TopSellingProductsSort.Revenue => grouped
                .OrderByDescending(product => product.RevenueAr)
                .ThenByDescending(product => product.Quantity)
                .ThenBy(product => product.ProductName)
                .ThenBy(product => product.VariantName),
            _ => throw new ArgumentOutOfRangeException(nameof(query), query.Sort, null)
        };

        return await ranked.Take(TopSellingProductsQuery.MaximumResultCount)
            .Select(product => new TopSellingProduct(
                product.ProductName,
                product.CategoryName,
                product.Gender,
                product.VariantName,
                product.Quantity,
                product.RevenueAr))
            .ToArrayAsync(cancellationToken);
    }
}
