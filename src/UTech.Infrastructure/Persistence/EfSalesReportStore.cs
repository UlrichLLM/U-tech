using System.Numerics;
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

    public async Task<SalesAnalysisReport> GetSalesAnalysisAsync(
        SalesAnalysisQuery query,
        CancellationToken cancellationToken)
    {
        var lines = await (
            from line in context.SaleLines.AsNoTracking()
            join sale in context.Sales.AsNoTracking() on line.SaleId equals sale.Id
            join variant in context.ProductVariants.AsNoTracking() on line.VariantId equals variant.Id
            join product in context.Products.AsNoTracking() on variant.ProductId equals product.Id
            join category in context.Categories.AsNoTracking() on product.CategoryId equals category.Id
            join seller in context.Users.AsNoTracking() on sale.SoldByUserId equals seller.Id
            where sale.Status == "Completed"
                && sale.BusinessDate >= query.Period.StartDate
                && sale.BusinessDate <= query.Period.EndDate
            orderby sale.Id, line.Id
            select new SaleAnalysisLine(
                line.Id,
                sale.Id,
                sale.DiscountAr,
                sale.TotalAr,
                seller.DisplayName,
                category.Name,
                line.Quantity,
                line.LineTotalAr,
                line.LineDiscountAr,
                line.UnitCostSnapshotAr))
            .ToArrayAsync(cancellationToken);

        var categoryTotals = new Dictionary<string, BreakdownAccumulator>(StringComparer.Ordinal);
        var sellerTotals = new Dictionary<string, BreakdownAccumulator>(StringComparer.Ordinal);
        long marginAr = 0;
        long costedLineCount = 0;
        long costedQuantity = 0;
        long uncostedLineCount = 0;
        long uncostedQuantity = 0;

        foreach (var saleLines in lines.GroupBy(line => line.SaleId))
        {
            var saleItems = saleLines.ToArray();
            var first = saleItems[0];
            var discountAllocations = AllocateGlobalDiscount(saleItems);
            var sellerTotal = GetAccumulator(sellerTotals, first.SellerName);
            sellerTotal.SaleIds.Add(first.SaleId);
            sellerTotal.Quantity = checked(
                sellerTotal.Quantity + saleItems.Sum(line => (long)line.Quantity));
            sellerTotal.RevenueAr = checked(sellerTotal.RevenueAr + first.SaleTotalAr);

            for (var index = 0; index < saleItems.Length; index++)
            {
                var line = saleItems[index];
                var categoryTotal = GetAccumulator(categoryTotals, line.CategoryName);
                categoryTotal.SaleIds.Add(line.SaleId);
                categoryTotal.Quantity = checked(categoryTotal.Quantity + line.Quantity);
                categoryTotal.RevenueAr = checked(
                    categoryTotal.RevenueAr + line.LineTotalAr - discountAllocations[index]);

                if (line.UnitCostSnapshotAr is { } unitCostAr)
                {
                    marginAr = checked(
                        marginAr
                        + line.LineTotalAr
                        - discountAllocations[index]
                        - checked(unitCostAr * line.Quantity));
                    costedLineCount++;
                    costedQuantity = checked(costedQuantity + line.Quantity);
                }
                else
                {
                    uncostedLineCount++;
                    uncostedQuantity = checked(uncostedQuantity + line.Quantity);
                }
            }
        }

        var payments = await (
            from payment in context.Payments.AsNoTracking()
            join sale in context.Sales.AsNoTracking() on payment.SaleId equals sale.Id
            join method in context.PaymentMethods.AsNoTracking()
                on payment.PaymentMethodId equals method.Id
            where sale.Status == "Completed"
                && sale.BusinessDate >= query.Period.StartDate
                && sale.BusinessDate <= query.Period.EndDate
            group payment by method.Name
            into paymentGroup
            orderby paymentGroup.Key
            select new PaymentMethodSales(
                paymentGroup.Key,
                paymentGroup.LongCount(),
                paymentGroup.Sum(payment => payment.AmountAr)))
            .ToArrayAsync(cancellationToken);

        var candidates = await (
            from variant in context.ProductVariants.AsNoTracking()
            join product in context.Products.AsNoTracking() on variant.ProductId equals product.Id
            join category in context.Categories.AsNoTracking() on product.CategoryId equals category.Id
            join color in context.Colors.AsNoTracking() on variant.ColorId equals color.Id
            join size in context.Sizes.AsNoTracking() on variant.SizeId equals size.Id
            where variant.QuantityOnHand > 0
            select new DeadStockCandidate(
                product.Name,
                category.Name,
                color.Name + " · " + size.Label,
                variant.QuantityOnHand,
                (
                    from line in context.SaleLines.AsNoTracking()
                    join sale in context.Sales.AsNoTracking() on line.SaleId equals sale.Id
                    where line.VariantId == variant.Id
                        && sale.Status == "Completed"
                        && sale.BusinessDate <= query.AsOfDate
                    select (DateOnly?)sale.BusinessDate)
                .Max()))
            .ToArrayAsync(cancellationToken);

        var deadStock = candidates
            .Select(candidate => new
            {
                Candidate = candidate,
                DaysWithoutSale = candidate.LastSoldOn is { } lastSoldOn
                    ? query.AsOfDate.DayNumber - lastSoldOn.DayNumber
                    : (int?)null
            })
            .Where(item => item.DaysWithoutSale is null
                || item.DaysWithoutSale >= query.DeadStockDays)
            .OrderBy(item => item.Candidate.ProductName, StringComparer.Ordinal)
            .ThenBy(item => item.Candidate.VariantName, StringComparer.Ordinal)
            .Select(item => new DeadStockVariant(
                item.Candidate.ProductName,
                item.Candidate.CategoryName,
                item.Candidate.VariantName,
                item.Candidate.QuantityOnHand,
                item.Candidate.LastSoldOn,
                item.DaysWithoutSale))
            .ToArray();

        return new SalesAnalysisReport(
            ToBreakdown(categoryTotals),
            ToBreakdown(sellerTotals),
            payments,
            new GrossMarginSummary(
                marginAr,
                costedLineCount,
                costedQuantity,
                uncostedLineCount,
                uncostedQuantity),
            deadStock);
    }

    private static long[] AllocateGlobalDiscount(IReadOnlyList<SaleAnalysisLine> lines)
    {
        var first = lines[0];
        var lineDiscountAr = lines.Sum(line => line.LineDiscountAr);
        var globalDiscountAr = checked(first.SaleDiscountAr - lineDiscountAr);
        if (globalDiscountAr < 0)
        {
            throw new InvalidOperationException("Sale discount is less than its line discounts.");
        }

        var lineTotalAr = lines.Sum(line => line.LineTotalAr);
        if (globalDiscountAr == 0)
        {
            return new long[lines.Count];
        }

        if (lineTotalAr <= 0)
        {
            throw new InvalidOperationException("A global discount cannot be allocated across zero-value lines.");
        }

        var shares = new long[lines.Count];
        var remainders = new BigInteger[lines.Count];
        long allocatedAr = 0;
        for (var index = 0; index < lines.Count; index++)
        {
            var numerator = (BigInteger)globalDiscountAr * lines[index].LineTotalAr;
            shares[index] = (long)(numerator / lineTotalAr);
            remainders[index] = numerator % lineTotalAr;
            allocatedAr = checked(allocatedAr + shares[index]);
        }

        var remainingAr = checked(globalDiscountAr - allocatedAr);
        var remainderOrder = Enumerable.Range(0, lines.Count)
            .OrderByDescending(index => remainders[index])
            .ThenBy(index => lines[index].LineId)
            .Take(checked((int)remainingAr));
        foreach (var index in remainderOrder)
        {
            shares[index] = checked(shares[index] + 1);
        }

        return shares;
    }

    private static BreakdownAccumulator GetAccumulator(
        IDictionary<string, BreakdownAccumulator> totals,
        string name)
    {
        if (!totals.TryGetValue(name, out var accumulator))
        {
            accumulator = new BreakdownAccumulator();
            totals.Add(name, accumulator);
        }

        return accumulator;
    }

    private static SalesBreakdownItem[] ToBreakdown(
        IReadOnlyDictionary<string, BreakdownAccumulator> totals) =>
        totals
            .Select(pair => new SalesBreakdownItem(
                pair.Key,
                pair.Value.SaleIds.Count,
                pair.Value.Quantity,
                pair.Value.RevenueAr))
            .OrderByDescending(item => item.RevenueAr)
            .ThenBy(item => item.Name, StringComparer.Ordinal)
            .ToArray();

    private sealed record SaleAnalysisLine(
        long LineId,
        long SaleId,
        long SaleDiscountAr,
        long SaleTotalAr,
        string SellerName,
        string CategoryName,
        int Quantity,
        long LineTotalAr,
        long LineDiscountAr,
        long? UnitCostSnapshotAr);

    private sealed record DeadStockCandidate(
        string ProductName,
        string CategoryName,
        string VariantName,
        int QuantityOnHand,
        DateOnly? LastSoldOn);

    private sealed class BreakdownAccumulator
    {
        public HashSet<long> SaleIds { get; } = [];

        public long Quantity { get; set; }

        public long RevenueAr { get; set; }
    }
}
