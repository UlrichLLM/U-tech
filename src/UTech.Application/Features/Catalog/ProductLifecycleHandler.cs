using UTech.Application.Abstractions;
using UTech.Domain.Common;
using UTech.Domain.Identity;

namespace UTech.Application.Features.Catalog;

public sealed class ProductLifecycleHandler(
    IProductLifecycleStore store,
    IAuthorizationService authorizationService,
    ICurrentUser currentUser,
    IBusinessClock businessClock)
{
    public async Task<Result<IReadOnlyList<CatalogVariantItem>>> GetVariantsAsync(
        long productId,
        CancellationToken cancellationToken)
    {
        var authorization = authorizationService.Ensure(Permission.ViewCatalog);
        if (!authorization.IsSuccess)
        {
            return Result<IReadOnlyList<CatalogVariantItem>>.Failure(authorization.Error);
        }

        if (productId <= 0)
        {
            return Failure<IReadOnlyList<CatalogVariantItem>>(
                "InvalidProduct",
                "Le produit sélectionné est invalide.");
        }

        return Result<IReadOnlyList<CatalogVariantItem>>.Success(
            await store.GetVariantsAsync(productId, cancellationToken));
    }

    public async Task<Result> DeactivateProductAsync(
        long productId,
        CancellationToken cancellationToken)
    {
        var authorization = authorizationService.Ensure(Permission.ManageCatalog);
        if (!authorization.IsSuccess)
        {
            return Result.Failure(authorization.Error);
        }

        if (productId <= 0)
        {
            return Failure("InvalidProduct", "Le produit sélectionné est invalide.");
        }

        return ToResult(await store.DeactivateProductAsync(
            productId,
            currentUser.Id,
            businessClock.UtcNow,
            cancellationToken));
    }

    public async Task<Result> DeactivateVariantAsync(
        long variantId,
        CancellationToken cancellationToken)
    {
        var authorization = authorizationService.Ensure(Permission.ManageCatalog);
        if (!authorization.IsSuccess)
        {
            return Result.Failure(authorization.Error);
        }

        if (variantId <= 0)
        {
            return Failure("InvalidVariant", "La variante sélectionnée est invalide.");
        }

        return ToResult(await store.DeactivateVariantAsync(
            variantId,
            currentUser.Id,
            businessClock.UtcNow,
            cancellationToken));
    }

    private static Result ToResult(CatalogLifecycleOutcome outcome) => outcome switch
    {
        CatalogLifecycleOutcome.Succeeded => Result.Success(),
        CatalogLifecycleOutcome.NotFound => Failure("NotFound", "Le produit ou la variante n'existe plus."),
        CatalogLifecycleOutcome.AlreadyInactive => Failure("AlreadyInactive", "Le produit ou la variante est déjà désactivé."),
        _ => throw new ArgumentOutOfRangeException(nameof(outcome), outcome, "Unknown catalog lifecycle outcome.")
    };

    private static Result<T> Failure<T>(string code, string message) =>
        Result<T>.Failure(new Error($"Catalog.Lifecycle.{code}", message));

    private static Result Failure(string code, string message) =>
        Result.Failure(new Error($"Catalog.Lifecycle.{code}", message));
}
