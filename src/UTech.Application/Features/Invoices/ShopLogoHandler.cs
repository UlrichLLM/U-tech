using UTech.Application.Abstractions;
using UTech.Domain.Common;
using UTech.Domain.Identity;

namespace UTech.Application.Features.Invoices;

public sealed class ShopLogoHandler(
    IShopLogoStore store,
    IAuthorizationService authorizationService)
{
    private const int MaximumLogoBytes = 2 * 1024 * 1024;
    private static readonly byte[] PngSignature = [137, 80, 78, 71, 13, 10, 26, 10];

    public async Task<Result<byte[]?>> GetAsync(CancellationToken cancellationToken)
    {
        var authorization = authorizationService.Ensure(Permission.ManageShopSettings);
        if (!authorization.IsSuccess)
        {
            return Result<byte[]?>.Failure(authorization.Error);
        }

        return Result<byte[]?>.Success(await store.GetAsync(cancellationToken));
    }

    public async Task<Result> SaveAsync(byte[]? logoBytes, CancellationToken cancellationToken)
    {
        var authorization = authorizationService.Ensure(Permission.ManageShopSettings);
        if (!authorization.IsSuccess)
        {
            return authorization;
        }

        if (logoBytes is not null && !IsSupportedLogo(logoBytes))
        {
            return Result.Failure(new Error(
                "Invoice.InvalidShopLogo",
                "Le logo doit être une image PNG ou JPEG de 2 Mo maximum."));
        }

        await store.SaveAsync(logoBytes?.ToArray(), cancellationToken);
        return Result.Success();
    }

    private static bool IsSupportedLogo(byte[] bytes) =>
        bytes.Length is > 0 and <= MaximumLogoBytes
        && (bytes.AsSpan().StartsWith(PngSignature)
            || (bytes.Length >= 3 && bytes[0] == 0xFF && bytes[1] == 0xD8 && bytes[2] == 0xFF));
}
