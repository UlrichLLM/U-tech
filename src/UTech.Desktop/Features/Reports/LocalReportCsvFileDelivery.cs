using System.ComponentModel;
using System.IO;
using Microsoft.Win32;
using UTech.Application.Abstractions;
using UTech.Application.Features.Reports;
using UTech.Desktop.Resources;
using UTech.Domain.Common;

namespace UTech.Desktop.Features.Reports;

public sealed class LocalReportCsvFileDelivery : IReportCsvFileDelivery
{
    public async Task<Result> SaveAsync(ReportCsvFile file, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(file);
        try
        {
            var dialog = new SaveFileDialog
            {
                AddExtension = true,
                DefaultExt = ".csv",
                FileName = file.FileName,
                Filter = Strings.ReportCsvFileFilter,
                Title = Strings.ReportCsvSaveDialogTitle
            };
            if (dialog.ShowDialog() != true)
            {
                return Result.Success();
            }

            await File.WriteAllBytesAsync(dialog.FileName, file.Content, cancellationToken);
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
                "Reports.CsvOutput.Failed",
                Strings.ReportCsvOutputFailed));
        }
    }
}
