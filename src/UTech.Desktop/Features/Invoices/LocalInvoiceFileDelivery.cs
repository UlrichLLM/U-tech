using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using Microsoft.Win32;
using UTech.Application.Abstractions;
using UTech.Application.Features.Invoices;
using UTech.Desktop.Resources;
using UTech.Domain.Common;

namespace UTech.Desktop.Features.Invoices;

public sealed class LocalInvoiceFileDelivery : IInvoiceFileDelivery
{
    public async Task<Result> SaveAndOpenAsync(
        InvoicePdfFile invoice,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(invoice);
        try
        {
            var dialog = new SaveFileDialog
            {
                AddExtension = true,
                DefaultExt = ".pdf",
                FileName = $"{invoice.Invoice.Number}.pdf",
                Filter = Strings.InvoicePdfFilter,
                Title = Strings.InvoiceSaveDialogTitle
            };
            if (dialog.ShowDialog() != true)
            {
                return Result.Success();
            }

            await File.WriteAllBytesAsync(dialog.FileName, invoice.Content, cancellationToken);
            if (Process.Start(new ProcessStartInfo(dialog.FileName) { UseShellExecute = true }) is null)
            {
                return Result.Failure(new Error(
                    "Invoice.Output.Failed",
                    Strings.InvoiceOutputFailed));
            }

            return Result.Success();
        }
        catch (Exception exception) when (exception is IOException
            or UnauthorizedAccessException
            or Win32Exception
            or InvalidOperationException
            or NotSupportedException
            or System.Security.SecurityException)
        {
            return Result.Failure(new Error(
                "Invoice.Output.Failed",
                Strings.InvoiceOutputFailed));
        }
    }
}
