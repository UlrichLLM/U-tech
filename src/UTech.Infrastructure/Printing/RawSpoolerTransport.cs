using System.ComponentModel;
using System.IO;
using System.Runtime.InteropServices;
using UTech.Application.Abstractions;

namespace UTech.Infrastructure.Printing;

public sealed class RawSpoolerTransport : IReceiptTransport
{
    private const int DocumentInfoLevel = 1;

    public async Task SendAsync(
        string printerName,
        ReadOnlyMemory<byte> data,
        CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(printerName);
        if (data.IsEmpty)
        {
            throw new ArgumentException("Receipt data cannot be empty.", nameof(data));
        }

        await Task.Run(
            () => SendRaw(printerName, data.ToArray(), cancellationToken),
            cancellationToken);
    }

    private static void SendRaw(string printerName, byte[] data, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (!OpenPrinter(printerName, out var printerHandle, IntPtr.Zero))
        {
            throw new Win32Exception(Marshal.GetLastWin32Error());
        }

        var documentStarted = false;
        var pageStarted = false;
        try
        {
            var documentInfo = new DocInfo
            {
                DocumentName = "U-tech receipt",
                DataType = "RAW"
            };
            if (StartDocPrinter(printerHandle, DocumentInfoLevel, ref documentInfo) == 0)
            {
                throw new Win32Exception(Marshal.GetLastWin32Error());
            }

            documentStarted = true;
            if (!StartPagePrinter(printerHandle))
            {
                throw new Win32Exception(Marshal.GetLastWin32Error());
            }

            pageStarted = true;
            cancellationToken.ThrowIfCancellationRequested();
            if (!WritePrinter(printerHandle, data, checked((uint)data.Length), out var written))
            {
                throw new Win32Exception(Marshal.GetLastWin32Error());
            }

            if (written != data.Length)
            {
                throw new IOException("The Windows print spooler accepted only part of the receipt.");
            }
        }
        finally
        {
            if (pageStarted)
            {
                EndPagePrinter(printerHandle);
            }

            if (documentStarted)
            {
                EndDocPrinter(printerHandle);
            }

            ClosePrinter(printerHandle);
        }
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct DocInfo
    {
        [MarshalAs(UnmanagedType.LPWStr)]
        public string DocumentName;

        [MarshalAs(UnmanagedType.LPWStr)]
        public string? OutputFile;

        [MarshalAs(UnmanagedType.LPWStr)]
        public string DataType;
    }

    [DllImport("winspool.drv", EntryPoint = "OpenPrinterW", SetLastError = true, CharSet = CharSet.Unicode)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool OpenPrinter(string printerName, out IntPtr printerHandle, IntPtr defaults);

    [DllImport("winspool.drv", EntryPoint = "ClosePrinter", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool ClosePrinter(IntPtr printerHandle);

    [DllImport("winspool.drv", EntryPoint = "StartDocPrinterW", SetLastError = true, CharSet = CharSet.Unicode)]
    private static extern uint StartDocPrinter(IntPtr printerHandle, int level, ref DocInfo documentInfo);

    [DllImport("winspool.drv", EntryPoint = "EndDocPrinter", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool EndDocPrinter(IntPtr printerHandle);

    [DllImport("winspool.drv", EntryPoint = "StartPagePrinter", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool StartPagePrinter(IntPtr printerHandle);

    [DllImport("winspool.drv", EntryPoint = "EndPagePrinter", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool EndPagePrinter(IntPtr printerHandle);

    [DllImport("winspool.drv", EntryPoint = "WritePrinter", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool WritePrinter(
        IntPtr printerHandle,
        byte[] buffer,
        uint bufferLength,
        out uint bytesWritten);
}
