namespace UTech.Infrastructure.Printing;

internal interface IWinspoolApi
{
    public int LastError { get; }

    public bool OpenPrinter(string printerName, out IntPtr printerHandle);

    public uint StartDocPrinter(IntPtr printerHandle, string documentName, string dataType);

    public bool StartPagePrinter(IntPtr printerHandle);

    public bool WritePrinter(IntPtr printerHandle, byte[] data, out uint bytesWritten);

    public bool EndPagePrinter(IntPtr printerHandle);

    public bool EndDocPrinter(IntPtr printerHandle);

    public bool ClosePrinter(IntPtr printerHandle);

    public IReadOnlyList<string> EnumPrinters();
}
