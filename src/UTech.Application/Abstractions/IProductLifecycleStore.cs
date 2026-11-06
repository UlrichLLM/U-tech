using UTech.Application.Features.Catalog;

namespace UTech.Application.Abstractions;

public interface IProductLifecycleStore
{
    public Task<IReadOnlyList<CatalogVariantItem>> GetVariantsAsync(
        long productId,
        CancellationToken cancellationToken);

    public Task<CatalogLifecycleOutcome> DeactivateProductAsync(
        long productId,
        long actorUserId,
        DateTime atUtc,
        CancellationToken cancellationToken);

    public Task<CatalogLifecycleOutcome> DeactivateVariantAsync(
        long variantId,
        long actorUserId,
        DateTime atUtc,
        CancellationToken cancellationToken);
}
