using UTech.Application.Abstractions;
using UTech.Application.Features.Identity;
using UTech.Domain.Common;
using UTech.Domain.Identity;

namespace UTech.Application.Features.Settings;

public sealed class ShopProfileHandler(
    IShopProfileStore store,
    IAuthorizationService authorizationService)
{
    public async Task<Result<ShopProfile>> GetAsync(CancellationToken cancellationToken)
    {
        var authorization = authorizationService.Ensure(Permission.ManageShopSettings);
        if (!authorization.IsSuccess)
        {
            return Result<ShopProfile>.Failure(authorization.Error);
        }

        return Result<ShopProfile>.Success(await store.GetAsync(cancellationToken));
    }

    public async Task<Result> SaveAsync(ShopProfile profile, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(profile);
        var authorization = authorizationService.Ensure(Permission.ManageShopSettings);
        if (!authorization.IsSuccess)
        {
            return authorization;
        }

        var normalized = Normalize(profile);
        var validationError = Validate(normalized);
        if (validationError is not null)
        {
            return Result.Failure(validationError);
        }

        await store.SaveAsync(normalized, cancellationToken);
        return Result.Success();
    }

    private static ShopProfile Normalize(ShopProfile profile) =>
        profile with
        {
            ShopName = profile.ShopName?.Trim() ?? string.Empty,
            Address = NullIfWhiteSpace(profile.Address),
            Phone = NullIfWhiteSpace(profile.Phone),
            Nif = NullIfWhiteSpace(profile.Nif),
            Stat = NullIfWhiteSpace(profile.Stat),
            TicketFooter = NullIfWhiteSpace(profile.TicketFooter)
        };

    private static string? NullIfWhiteSpace(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static Error? Validate(ShopProfile profile) =>
        string.IsNullOrWhiteSpace(profile.ShopName)
            || profile.ShopName.Length > 120
            || profile.Address is { Length: > 240 }
            || profile.Phone is { Length: > 40 }
            || profile.Nif is { Length: > 40 }
            || profile.Stat is { Length: > 40 }
            || profile.TicketFooter is { Length: > 500 }
            || profile.MaxSellerDiscountBp is < 0 or > 10_000
            || profile.LowStockDefault is < 0 or > 100_000
            ? new Error(
                "Settings.InvalidShopProfile",
                "Les paramètres de la boutique sont invalides.")
            : null;
}
