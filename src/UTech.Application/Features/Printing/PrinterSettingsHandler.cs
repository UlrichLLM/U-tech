using UTech.Application.Abstractions;
using UTech.Domain.Common;
using UTech.Domain.Identity;

namespace UTech.Application.Features.Printing;

public sealed class PrinterSettingsHandler(
    IPrinterSettingsStore store,
    IAuthorizationService authorizationService)
{
    public async Task<Result<PrinterSettings>> GetAsync(CancellationToken cancellationToken)
    {
        var authorization = authorizationService.Ensure(Permission.ManageShopSettings);
        if (!authorization.IsSuccess)
        {
            return Result<PrinterSettings>.Failure(authorization.Error);
        }

        return Result<PrinterSettings>.Success(await store.GetAsync(cancellationToken));
    }

    public async Task<Result> SaveAsync(
        PrinterSettings settings,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(settings);
        var authorization = authorizationService.Ensure(Permission.ManageShopSettings);
        if (!authorization.IsSuccess)
        {
            return authorization;
        }

        var validationError = Validate(settings);
        if (validationError is not null)
        {
            return Result.Failure(validationError);
        }

        await store.SaveAsync(
            settings with
            {
                PrinterName = string.IsNullOrWhiteSpace(settings.PrinterName)
                ? null
                : settings.PrinterName.Trim()
            },
            cancellationToken);
        return Result.Success();
    }

    internal static Error? Validate(PrinterSettings settings) =>
        (settings.PrinterName is { Length: > 256 }
            || settings.ReceiptColumns is < 20 or > 64
            || settings.EscPosCodePageIndex is < 0 or > byte.MaxValue
            || settings.DotNetCodePage is not (437 or 850 or 858 or 1252))
            ? new Error(
                "Printing.InvalidSettings",
                "Les paramètres d'impression sont invalides.")
            : null;
}
