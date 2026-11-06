using UTech.Application.Abstractions;
using UTech.Domain.Common;
using UTech.Domain.Identity;

namespace UTech.Application.Features.Catalog;

public sealed class CreateProductHandler(
    ICatalogStore catalogStore,
    IAuthorizationService authorizationService,
    ICurrentUser currentUser,
    IProductImageStorage productImageStorage,
    IBusinessClock businessClock)
{
    public async Task<Result<CatalogOptions>> GetOptionsAsync(CancellationToken cancellationToken)
    {
        var authorization = authorizationService.Ensure(Permission.ManageCatalog);
        if (!authorization.IsSuccess)
        {
            return Result<CatalogOptions>.Failure(authorization.Error);
        }

        return Result<CatalogOptions>.Success(
            await catalogStore.GetOptionsAsync(cancellationToken));
    }

    public async Task<Result<CreatedProductSummary>> ExecuteAsync(
        CreateProductCommand command,
        CancellationToken cancellationToken,
        string? imageSourcePath = null)
    {
        var authorization = authorizationService.Ensure(Permission.ManageCatalog);
        if (!authorization.IsSuccess)
        {
            return Result<CreatedProductSummary>.Failure(authorization.Error);
        }

        var name = command.Name?.Trim();
        var description = string.IsNullOrWhiteSpace(command.Description)
            ? null
            : command.Description.Trim();
        if (string.IsNullOrWhiteSpace(name)
            || name.Length > 120
            || description?.Length > 500
            || command.CategoryId <= 0
            || !Enum.IsDefined(command.Gender)
            || command.SalePriceAr < 0
            || command.WholesalePriceAr is < 0
            || command.CostPriceAr is < 0
            || command.Variants is null
            || command.Variants.Count == 0
            || command.Variants.Any(variant =>
                variant.ColorId <= 0
                || variant.SizeId <= 0
                || variant.PriceOverrideAr is < 0)
            || command.Variants
                .Select(variant => (variant.ColorId, variant.SizeId))
                .Distinct()
                .Count() != command.Variants.Count)
        {
            return Result<CreatedProductSummary>.Failure(new Error(
                "Catalog.Product.InvalidInput",
                "Vérifiez le nom, la catégorie, les prix et les variantes du produit."));
        }

        ProductImageFiles? images = null;
        if (!string.IsNullOrWhiteSpace(imageSourcePath))
        {
            var storedImages = productImageStorage.Store(imageSourcePath);
            if (!storedImages.IsSuccess)
            {
                return Result<CreatedProductSummary>.Failure(storedImages.Error);
            }

            images = storedImages.Value;
        }

        var imagesRetained = false;
        try
        {
            var outcome = await catalogStore.CreateProductAsync(
                command with
                {
                    Name = name,
                    Description = description,
                    Images = images,
                    WholesalePriceAr = command.WholesalePriceAr ?? command.SalePriceAr
                },
                currentUser.Id,
                businessClock.UtcNow,
                cancellationToken);
            if (outcome.Outcome == CatalogSaveOutcome.Succeeded && outcome.Product is not null)
            {
                imagesRetained = true;
                return Result<CreatedProductSummary>.Success(outcome.Product);
            }

            return outcome.Outcome switch
            {
                CatalogSaveOutcome.InvalidCategory => Failure("InvalidCategory", "La catégorie sélectionnée est inactive ou inexistante."),
                CatalogSaveOutcome.InvalidColor => Failure("InvalidColor", "Une couleur sélectionnée est inactive ou inexistante."),
                CatalogSaveOutcome.InvalidSize => Failure("InvalidSize", "Une taille ne correspond pas au référentiel actif de la catégorie."),
                CatalogSaveOutcome.DuplicateVariant => Failure("DuplicateVariant", "Une variante de ce produit existe déjà."),
                CatalogSaveOutcome.SequenceExhausted => Failure("SequenceExhausted", "La séquence de codes disponibles est épuisée."),
                CatalogSaveOutcome.Succeeded => throw new InvalidOperationException(
                    "A successful catalog save must return the created product."),
                _ => throw new InvalidOperationException($"Unknown catalog save outcome '{outcome.Outcome}'.")
            };
        }
        finally
        {
            if (images is not null && !imagesRetained)
            {
                productImageStorage.Delete(images);
            }
        }
    }

    private static Result<CreatedProductSummary> Failure(string code, string message) =>
        Result<CreatedProductSummary>.Failure(new Error($"Catalog.Product.{code}", message));
}
