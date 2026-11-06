using UTech.Application.Abstractions;
using UTech.Application.Features.Cash;
using UTech.Application.Features.Sales;
using UTech.Domain.Cash;
using UTech.Domain.Common;
using UTech.Domain.Identity;

namespace UTech.Application.Features.Printing;

public sealed class PrintCashReportHandler(
    IReceiptPrinter printer,
    IPrinterSettingsStore settingsStore,
    IAuthorizationService authorizationService)
{
    public Task<ReceiptPrintOutcome> PrintRemittanceSlipAsync(
        CashRemittanceSlip slip,
        CashReportLabels labels,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(slip);
        ArgumentNullException.ThrowIfNull(labels);
        return PrintAsync(
            Permission.ManageCashSession,
            columns => CashReportDocumentBuilder.BuildRemittanceSlip(slip, labels, columns),
            cancellationToken);
    }

    public Task<ReceiptPrintOutcome> PrintDailySummaryAsync(
        CashJournalSummary summary,
        DateOnly businessDate,
        CashReportLabels labels,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(summary);
        ArgumentNullException.ThrowIfNull(labels);
        return PrintAsync(
            Permission.ViewCurrentCashJournal,
            columns => CashReportDocumentBuilder.BuildDailySummary(
                summary,
                businessDate,
                labels,
                columns),
            cancellationToken);
    }

    private async Task<ReceiptPrintOutcome> PrintAsync(
        Permission permission,
        Func<int, ReceiptDocument> buildDocument,
        CancellationToken cancellationToken)
    {
        var authorization = authorizationService.Ensure(permission);
        if (!authorization.IsSuccess)
        {
            return new ReceiptPrintOutcome(authorization);
        }

        var settings = await settingsStore.GetAsync(cancellationToken);
        var settingsError = PrinterSettingsHandler.Validate(settings);
        if (settingsError is not null)
        {
            return new ReceiptPrintOutcome(Result.Failure(settingsError));
        }

        var document = buildDocument(settings.ReceiptColumns);
        if (string.IsNullOrWhiteSpace(settings.PrinterName))
        {
            return new ReceiptPrintOutcome(
                Result.Failure(new Error(
                    "Printer.Unavailable",
                    "Aucune imprimante n'est configurée.")),
                TextPreviewRenderer.Render(document));
        }

        return new ReceiptPrintOutcome(
            await printer.PrintAsync(document, settings, cancellationToken));
    }
}
