using UTech.Application.Abstractions;
using UTech.Application.Features.Sales;
using UTech.Domain.Common;
using UTech.Domain.Identity;

namespace UTech.Application.Features.Printing;

public sealed class TestReceiptPrinterHandler(
    IReceiptPrinter receiptPrinter,
    IAuthorizationService authorizationService)
{
    public async Task<Result> ExecuteAsync(
        ReceiptDocument document,
        PrinterSettings settings,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(document);
        ArgumentNullException.ThrowIfNull(settings);
        var authorization = authorizationService.Ensure(Permission.ManageShopSettings);
        if (!authorization.IsSuccess)
        {
            return authorization;
        }

        var validationError = PrinterSettingsHandler.Validate(settings);
        if (validationError is not null)
        {
            return Result.Failure(validationError);
        }

        return await receiptPrinter.PrintAsync(document, settings, cancellationToken);
    }
}
