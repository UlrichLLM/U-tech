using UTech.Application.Abstractions;
using UTech.Domain.Common;
using UTech.Domain.Identity;

namespace UTech.Application.Features.Catalog;

public sealed class ListProductsHandler(
    ICatalogStore catalogStore,
    IAuthorizationService authorizationService)
{
    private const int MaximumPageSize = 100;

    public async Task<Result<CatalogOptions>> GetOptionsAsync(CancellationToken cancellationToken)
    {
        var authorization = authorizationService.Ensure(Permission.ViewCatalog);
        if (!authorization.IsSuccess)
        {
            return Result<CatalogOptions>.Failure(authorization.Error);
        }

        return Result<CatalogOptions>.Success(
            await catalogStore.GetOptionsAsync(cancellationToken));
    }

    public async Task<Result<PagedCatalogProducts>> ExecuteAsync(
        ProductListQuery query,
        CancellationToken cancellationToken)
    {
        var authorization = authorizationService.Ensure(Permission.ViewCatalog);
        if (!authorization.IsSuccess)
        {
            return Result<PagedCatalogProducts>.Failure(authorization.Error);
        }

        if (query.PageIndex < 0
            || query.PageSize is < 1 or > MaximumPageSize
            || query.PageIndex > int.MaxValue / query.PageSize
            || query.CategoryId is <= 0
            || query.ColorId is <= 0
            || query.SizeId is <= 0
            || query.SearchText?.Length > 120
            || query.Gender is { } gender && !Enum.IsDefined(gender))
        {
            return Result<PagedCatalogProducts>.Failure(new Error(
                "Catalog.Product.InvalidPage",
                "Les critères de recherche ou de pagination sont invalides."));
        }

        var normalizedQuery = query with { SearchText = query.SearchText?.Trim() };
        var page = await catalogStore.GetProductsAsync(normalizedQuery, cancellationToken);
        if (authorizationService.Ensure(Permission.ViewCostAndMargin).IsSuccess)
        {
            return Result<PagedCatalogProducts>.Success(page);
        }

        return Result<PagedCatalogProducts>.Success(page with
        {
            Items = page.Items
                .Select(product => product with { CostPriceAr = null })
                .ToArray()
        });
    }
}
