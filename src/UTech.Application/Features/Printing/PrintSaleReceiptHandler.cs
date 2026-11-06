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
    public async Task<ReceiptPrintOutcome> ExecuteAsync(
        long saleId,
        ReceiptLabels labels,
        CancellationToken cancellationToken,
        bool isReprint = false)
    {
        ArgumentNullException.ThrowIfNull(labels);

        var authorization = authorizationService.Ensure(Permission.ReprintCurrentTicket);
        if (!authorization.IsSuccess)
        {
            return new ReceiptPrintOutcome(authorization);
        }

        if (saleId <= 0)
        {
            return new ReceiptPrintOutcome(Result.Failure(new Error(
                "Printing.InvalidSale",
                "La vente à imprimer est invalide.")));
        }

        var data = await store.GetAsync(
            saleId,
            currentUser.Id,
            currentUser.Role == Role.Owner,
            cancellationToken,
            isDuplicate: isReprint);
        if (data is null)
        {
            return new ReceiptPrintOutcome(Result.Failure(new Error(
                "Printing.SaleNotFound",
                "Le ticket de cette vente n'est pas disponible.")));
        }

        if (isReprint)
        {
            await store.RecordReprintAsync(saleId, currentUser.Id, cancellationToken);
        }

        var document = ReceiptDocumentBuilder.Build(
            data.Sale,
            labels,
            data.PrinterSettings.ReceiptColumns);
        var settingsError = PrinterSettingsHandler.Validate(data.PrinterSettings);
        if (settingsError is not null)
        {
            return new ReceiptPrintOutcome(Result.Failure(settingsError));
        }

        if (string.IsNullOrWhiteSpace(data.PrinterSettings.PrinterName))
        {
            return new ReceiptPrintOutcome(
                Result.Failure(new Error(
                    "Printer.Unavailable",
                    "Aucune imprimante n'est configurée.")),
                TextPreviewRenderer.Render(document));
        }

        return new ReceiptPrintOutcome(
            await printer.PrintAsync(document, data.PrinterSettings, cancellationToken));
    }
}
