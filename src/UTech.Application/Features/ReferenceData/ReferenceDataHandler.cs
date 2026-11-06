using System.Text.RegularExpressions;
using UTech.Application.Abstractions;
using UTech.Domain.Common;
using UTech.Domain.Identity;

namespace UTech.Application.Features.ReferenceData;

public sealed partial class ReferenceDataHandler(
    IReferenceDataStore referenceDataStore,
    IAuthorizationService authorizationService,
    ICurrentUser currentUser,
    IBusinessClock businessClock)
{
    public async Task<Result<ReferenceDataSnapshot>> ListAsync(CancellationToken cancellationToken)
    {
        var authorization = authorizationService.Ensure(Permission.ManageReferenceData);
        if (!authorization.IsSuccess)
        {
            return Result<ReferenceDataSnapshot>.Failure(authorization.Error);
        }

        return Result<ReferenceDataSnapshot>.Success(
            await referenceDataStore.ListAsync(cancellationToken));
    }

    public async Task<Result> SaveCategoryAsync(
        CategoryReference category,
        CancellationToken cancellationToken)
    {
        var authorization = authorizationService.Ensure(Permission.ManageReferenceData);
        if (!authorization.IsSuccess)
        {
            return authorization;
        }

        var code = category.Code.Trim().ToUpperInvariant();
        var name = category.Name.Trim();
        if (!CategoryCodeRegex().IsMatch(code)
            || name.Length is 0 or > 80
            || category.SizeScaleId <= 0
            || category.SortOrder < 0)
        {
            return Result.Failure(new Error(
                "ReferenceData.InvalidCategory",
                "Le code catégorie doit contenir 3 lettres majuscules, avec un nom, un référentiel et un ordre valides."));
        }

        return await SaveAsync(
            referenceDataStore.SaveCategoryAsync(
                category with { Code = code, Name = name },
                currentUser.Id,
                businessClock.UtcNow,
                cancellationToken));
    }

    public async Task<Result> SaveSizeAsync(SizeReference size, CancellationToken cancellationToken)
    {
        var authorization = authorizationService.Ensure(Permission.ManageReferenceData);
        if (!authorization.IsSuccess)
        {
            return authorization;
        }

        var code = size.Code.Trim().ToUpperInvariant();
        var label = size.Label.Trim();
        if (!SizeCodeRegex().IsMatch(code)
            || label.Length is 0 or > 20
            || size.SizeScaleId <= 0
            || size.SortOrder < 0)
        {
            return Result.Failure(new Error(
                "ReferenceData.InvalidSize",
                "Le code de taille doit être alphanumérique (1 à 8 caractères) et ses autres champs valides."));
        }

        return await SaveAsync(
            referenceDataStore.SaveSizeAsync(
                size with { Code = code, Label = label },
                currentUser.Id,
                businessClock.UtcNow,
                cancellationToken));
    }

    public async Task<Result> SaveColorAsync(ColorReference color, CancellationToken cancellationToken)
    {
        var authorization = authorizationService.Ensure(Permission.ManageReferenceData);
        if (!authorization.IsSuccess)
        {
            return authorization;
        }

        var code = color.Code.Trim().ToUpperInvariant();
        var name = color.Name.Trim();
        var hex = string.IsNullOrWhiteSpace(color.Hex) ? null : color.Hex.Trim().ToUpperInvariant();
        if (!ColorCodeRegex().IsMatch(code)
            || name.Length is 0 or > 40
            || (hex is not null && !HexColorRegex().IsMatch(hex)))
        {
            return Result.Failure(new Error(
                "ReferenceData.InvalidColor",
                "Le code couleur doit contenir 3 lettres, le nom être valide et la couleur hexadécimale au format #RRGGBB."));
        }

        return await SaveAsync(
            referenceDataStore.SaveColorAsync(
                color with { Code = code, Name = name, Hex = hex },
                currentUser.Id,
                businessClock.UtcNow,
                cancellationToken));
    }

    public async Task<Result> SavePaymentMethodAsync(
        PaymentMethodReference paymentMethod,
        CancellationToken cancellationToken)
    {
        var authorization = authorizationService.Ensure(Permission.ManageReferenceData);
        if (!authorization.IsSuccess)
        {
            return authorization;
        }

        var code = paymentMethod.Code.Trim().ToUpperInvariant();
        var name = paymentMethod.Name.Trim();
        if (!PaymentCodeRegex().IsMatch(code)
            || name.Length is 0 or > 40
            || paymentMethod.SortOrder < 0)
        {
            return Result.Failure(new Error(
                "ReferenceData.InvalidPaymentMethod",
                "Le code du mode de paiement doit être valide et le nom obligatoire (40 caractères maximum)."));
        }

        return await SaveAsync(
            referenceDataStore.SavePaymentMethodAsync(
                paymentMethod with { Code = code, Name = name },
                currentUser.Id,
                businessClock.UtcNow,
                cancellationToken));
    }

    private static async Task<Result> SaveAsync(Task<ReferenceDataSaveOutcome> saveTask)
    {
        var outcome = await saveTask;
        return outcome switch
        {
            ReferenceDataSaveOutcome.Succeeded => Result.Success(),
            ReferenceDataSaveOutcome.NotFound => Result.Failure(new Error(
                "ReferenceData.NotFound",
                "L'élément à modifier n'existe plus.")),
            ReferenceDataSaveOutcome.DuplicateCode => Result.Failure(new Error(
                "ReferenceData.DuplicateCode",
                "Ce code est déjà utilisé dans ce référentiel.")),
            ReferenceDataSaveOutcome.InvalidSizeScale => Result.Failure(new Error(
                "ReferenceData.InvalidSizeScale",
                "Le référentiel de tailles sélectionné n'existe pas.")),
            ReferenceDataSaveOutcome.LastActiveCashMethod => Result.Failure(new Error(
                "ReferenceData.LastActiveCashMethod",
                "Au moins un mode de paiement en espèces doit rester actif.")),
            ReferenceDataSaveOutcome.CategoryHasProducts => Result.Failure(new Error(
                "ReferenceData.CategoryHasProducts",
                "Le référentiel de tailles d'une catégorie ayant des produits ne peut pas être modifié.")),
            _ => throw new ArgumentOutOfRangeException(nameof(saveTask), outcome, "Unknown reference-data outcome.")
        };
    }

    [GeneratedRegex("^[A-Z]{3}$", RegexOptions.CultureInvariant)]
    private static partial Regex CategoryCodeRegex();

    [GeneratedRegex("^[A-Z0-9]{1,8}$", RegexOptions.CultureInvariant)]
    private static partial Regex SizeCodeRegex();

    [GeneratedRegex("^[A-Z]{3}$", RegexOptions.CultureInvariant)]
    private static partial Regex ColorCodeRegex();

    [GeneratedRegex("^[A-Z0-9_]{2,16}$", RegexOptions.CultureInvariant)]
    private static partial Regex PaymentCodeRegex();

    [GeneratedRegex("^#[0-9A-F]{6}$", RegexOptions.CultureInvariant)]
    private static partial Regex HexColorRegex();
}
