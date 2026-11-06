using System.ComponentModel;
using UTech.Application.Abstractions;
using UTech.Domain.Common;

namespace UTech.Infrastructure.Printing;

public sealed class RawSpoolerTransport : IReceiptTransport
{
    private readonly IWinspoolApi _winspool;

    public RawSpoolerTransport()
        : this(new NativeWinspoolApi())
    {
    }

    internal RawSpoolerTransport(IWinspoolApi winspool) =>
        _winspool = winspool ?? throw new ArgumentNullException(nameof(winspool));

    public async Task<Result> SendAsync(
        string printerName,
        ReadOnlyMemory<byte> data,
        CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(printerName);
        if (data.IsEmpty)
        {
            throw new ArgumentException("Receipt data cannot be empty.", nameof(data));
        }

        return await Task.Run(
            () => SendRaw(printerName, data.ToArray(), cancellationToken),
            cancellationToken);
    }

    private Result SendRaw(string printerName, byte[] data, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (!_winspool.OpenPrinter(printerName, out var printerHandle))
        {
            return Unavailable(_winspool.LastError);
        }

        var documentStarted = false;
        var pageStarted = false;
        Error? failure = null;
        try
        {
            if (_winspool.StartDocPrinter(printerHandle, "U-tech receipt", "RAW") == 0)
            {
                failure = WindowsFailure();
            }
            else
            {
                documentStarted = true;
            }

            if (failure is null && !_winspool.StartPagePrinter(printerHandle))
            {
                failure = WindowsFailure();
            }
            else if (failure is null)
            {
                pageStarted = true;
            }

            if (failure is null)
            {
                cancellationToken.ThrowIfCancellationRequested();
                if (!_winspool.WritePrinter(printerHandle, data, out var written))
                {
                    failure = WindowsFailure();
                }
                else if (written != data.Length)
                {
                    failure = new Error(
                        "Printer.Unavailable",
                        "Le spooler Windows n'a pas accepté l'intégralité du ticket.");
                }
            }
        }
        catch (Win32Exception exception)
        {
            failure = Unavailable(exception.NativeErrorCode).Error;
        }
        finally
        {
            if (pageStarted && !_winspool.EndPagePrinter(printerHandle) && failure is null)
            {
                failure = WindowsFailure();
            }

            if (documentStarted && !_winspool.EndDocPrinter(printerHandle) && failure is null)
            {
                failure = WindowsFailure();
            }

            if (!_winspool.ClosePrinter(printerHandle) && failure is null)
            {
                failure = WindowsFailure();
            }
        }

        return failure is null
            ? Result.Success()
            : Result.Failure(failure);
    }

    private Error WindowsFailure() =>
        Unavailable(_winspool.LastError).Error;

    private static Result Unavailable(int errorCode) =>
        Result.Failure(new Error(
            "Printer.Unavailable",
            $"L'imprimante n'est pas disponible (erreur Windows {errorCode}). Vérifiez sa connexion et sa configuration."));
}
