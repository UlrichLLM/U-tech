using UTech.Application.Features.Catalog;

namespace UTech.Application.Abstractions;

public interface ICatalogStore
{
    public Task<CatalogOptions> GetOptionsAsync(CancellationToken cancellationToken);

    public Task<CatalogCreationResult> CreateProductAsync(
        CreateProductCommand command,
        long actorUserId,
        DateTime createdAtUtc,
        CancellationToken cancellationToken);

    public Task<PagedCatalogProducts> GetProductsAsync(
        ProductListQuery query,
        CancellationToken cancellationToken);
}
