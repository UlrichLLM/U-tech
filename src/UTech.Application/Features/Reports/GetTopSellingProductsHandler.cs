using UTech.Application.Abstractions;
using UTech.Domain.Common;
using UTech.Domain.Identity;

namespace UTech.Application.Features.Reports;

public sealed class GetTopSellingProductsHandler(
    ISalesReportStore store,
    IAuthorizationService authorizationService)
{
    public async Task<Result<IReadOnlyList<SalesReportCategory>>> GetCategoryOptionsAsync(
        CancellationToken cancellationToken)
    {
        var authorization = authorizationService.Ensure(Permission.ViewSalesHistory);
        if (!authorization.IsSuccess)
        {
            return Result<IReadOnlyList<SalesReportCategory>>.Failure(authorization.Error);
        }

        return Result<IReadOnlyList<SalesReportCategory>>.Success(
            await store.GetSalesReportCategoriesAsync(cancellationToken));
    }

    public async Task<Result<IReadOnlyList<TopSellingProduct>>> ExecuteAsync(
        TopSellingProductsQuery query,
        CancellationToken cancellationToken)
    {
        var authorization = authorizationService.Ensure(Permission.ViewSalesHistory);
        if (!authorization.IsSuccess)
        {
            return Result<IReadOnlyList<TopSellingProduct>>.Failure(authorization.Error);
        }

        if (query.Period.EndDate < query.Period.StartDate
            || query.CategoryId is <= 0
            || query.Gender is { } gender && !Enum.IsDefined(gender)
            || !Enum.IsDefined(query.Sort))
        {
            return Result<IReadOnlyList<TopSellingProduct>>.Failure(new Error(
                "Reports.TopProducts.InvalidQuery",
                "Les critères du classement des produits sont invalides."));
        }

        var products = await store.GetTopSellingProductsAsync(query, cancellationToken);
        return Result<IReadOnlyList<TopSellingProduct>>.Success(
            products.Take(TopSellingProductsQuery.MaximumResultCount).ToArray());
    }
}
