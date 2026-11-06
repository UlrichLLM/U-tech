using System.ComponentModel;
using System.IO;
using UTech.Application.Abstractions;
using UTech.Application.Features.Printing;
using UTech.Application.Features.Sales;
using UTech.Domain.Common;

namespace UTech.Infrastructure.Printing;

public sealed class EscPosReceiptPrinter(IReceiptTransport transport) : IReceiptPrinter
{
    public async Task<Result> PrintAsync(
        ReceiptDocument document,
        PrinterSettings settings,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(document);
        ArgumentNullException.ThrowIfNull(settings);
        if (string.IsNullOrWhiteSpace(settings.PrinterName))
        {
            return Result.Failure(new Error(
                "Printing.PrinterNotConfigured",
                "Aucune imprimante de tickets n'est configurée."));
        }

        try
        {
            var receipt = document with { Columns = settings.ReceiptColumns };
            var codePage = new ReceiptCodePage(
                settings.EscPosCodePageIndex,
                settings.DotNetCodePage);
            var bytes = EscPosRenderer.Render(receipt, codePage);
            await transport.SendAsync(settings.PrinterName, bytes, cancellationToken);
            return Result.Success();
        }
        catch (Exception exception) when (
            exception is ArgumentException
            or IOException
            or UnauthorizedAccessException
            or Win32Exception)
        {
            return Result.Failure(new Error(
                "Printing.Failed",
                "L'impression a échoué. Vérifiez le nom et l'état de l'imprimante."));
        }
    }
}
