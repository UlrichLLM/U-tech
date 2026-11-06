using UTech.Application.Abstractions;
using UTech.Application.Features.Sales;
using UTech.Domain.Common;
using UTech.Domain.Identity;

namespace UTech.Application.Features.Printing;

public sealed class PrintSaleReceiptHandler(
    IReceiptStore store,
    IReceiptPrinter printer,
    IAuthorizationService authorizationService,
    ICurrentUser currentUser)
{
    public async Task<Result> ExecuteAsync(
        long saleId,
        ReceiptLabels labels,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(labels);

        var authorization = authorizationService.Ensure(Permission.ReprintCurrentTicket);
        if (!authorization.IsSuccess)
        {
            return authorization;
        }

        if (saleId <= 0)
        {
            return Result.Failure(new Error(
                "Printing.InvalidSale",
                "La vente à imprimer est invalide."));
        }

        var data = await store.GetAsync(
            saleId,
            currentUser.Id,
            currentUser.Role == Role.Owner,
            cancellationToken);
        if (data is null)
        {
            return Result.Failure(new Error(
                "Printing.SaleNotFound",
                "Le ticket de cette vente n'est pas disponible."));
        }

        var settingsError = PrinterSettingsHandler.Validate(data.PrinterSettings);
        if (settingsError is not null)
        {
            return Result.Failure(settingsError);
        }

        var document = ReceiptDocumentBuilder.Build(
            data.Sale,
            labels,
            data.PrinterSettings.ReceiptColumns);
        return await printer.PrintAsync(document, data.PrinterSettings, cancellationToken);
    }
}
