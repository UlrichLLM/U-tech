using System.ComponentModel;
using System.Runtime.InteropServices;

namespace UTech.Infrastructure.Printing;

internal sealed class NativeWinspoolApi : IWinspoolApi
{
    private const uint PrinterEnumLocal = 0x00000002;
    private const uint PrinterEnumConnections = 0x00000004;
    private const uint PrinterInfoLevel = 4;

    public int LastError => Marshal.GetLastWin32Error();

    public bool OpenPrinter(string printerName, out IntPtr printerHandle) =>
        OpenPrinterNative(printerName, out printerHandle, IntPtr.Zero);

    public uint StartDocPrinter(IntPtr printerHandle, string documentName, string dataType)
    {
        var document = new DocInfo
        {
            DocumentName = documentName,
            DataType = dataType
        };
        return StartDocPrinterNative(printerHandle, 1, ref document);
    }

    public bool StartPagePrinter(IntPtr printerHandle) =>
        StartPagePrinterNative(printerHandle);

    public bool WritePrinter(IntPtr printerHandle, byte[] data, out uint bytesWritten) =>
        WritePrinterNative(printerHandle, data, checked((uint)data.Length), out bytesWritten);

    public bool EndPagePrinter(IntPtr printerHandle) =>
        EndPagePrinterNative(printerHandle);

    public bool EndDocPrinter(IntPtr printerHandle) =>
        EndDocPrinterNative(printerHandle);

    public bool ClosePrinter(IntPtr printerHandle) =>
        ClosePrinterNative(printerHandle);

    public IReadOnlyList<string> EnumPrinters()
    {
        _ = EnumPrintersNative(
            PrinterEnumLocal | PrinterEnumConnections,
            null,
            PrinterInfoLevel,
            IntPtr.Zero,
            0,
            out var bytesNeeded,
            out _);
        var error = Marshal.GetLastWin32Error();
        if (bytesNeeded == 0)
        {
            if (error is 0 or 122)
            {
                return [];
            }

            throw new Win32Exception(error);
        }

        var buffer = Marshal.AllocHGlobal(checked((int)bytesNeeded));
        try
        {
            if (!EnumPrintersNative(
                    PrinterEnumLocal | PrinterEnumConnections,
                    null,
                    PrinterInfoLevel,
                    buffer,
                    bytesNeeded,
                    out _,
                    out var returned))
            {
                throw new Win32Exception(Marshal.GetLastWin32Error());
            }

            var size = Marshal.SizeOf<PrinterInfo4>();
            var names = new List<string>(checked((int)returned));
            for (var index = 0; index < returned; index++)
            {
                var info = Marshal.PtrToStructure<PrinterInfo4>(
                    IntPtr.Add(buffer, checked((int)index * size)));
                if (Marshal.PtrToStringUni(info.PrinterName) is { } name)
                {
                    names.Add(name);
                }
            }

            return names;
        }
        finally
        {
            Marshal.FreeHGlobal(buffer);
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

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct PrinterInfo4
    {
        public IntPtr PrinterName;

        public IntPtr ServerName;

        public uint Attributes;
    }

    [DllImport("winspool.drv", EntryPoint = "OpenPrinterW", SetLastError = true, CharSet = CharSet.Unicode)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool OpenPrinterNative(string printerName, out IntPtr printerHandle, IntPtr defaults);

    [DllImport("winspool.drv", EntryPoint = "ClosePrinter", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool ClosePrinterNative(IntPtr printerHandle);

    [DllImport("winspool.drv", EntryPoint = "StartDocPrinterW", SetLastError = true, CharSet = CharSet.Unicode)]
    private static extern uint StartDocPrinterNative(IntPtr printerHandle, int level, ref DocInfo documentInfo);

    [DllImport("winspool.drv", EntryPoint = "EndDocPrinter", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool EndDocPrinterNative(IntPtr printerHandle);

    [DllImport("winspool.drv", EntryPoint = "StartPagePrinter", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool StartPagePrinterNative(IntPtr printerHandle);

    [DllImport("winspool.drv", EntryPoint = "EndPagePrinter", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool EndPagePrinterNative(IntPtr printerHandle);

    [DllImport("winspool.drv", EntryPoint = "WritePrinter", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool WritePrinterNative(
        IntPtr printerHandle,
        byte[] buffer,
        uint bufferLength,
        out uint bytesWritten);

    [DllImport("winspool.drv", EntryPoint = "EnumPrintersW", SetLastError = true, CharSet = CharSet.Unicode)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool EnumPrintersNative(
        uint flags,
        string? name,
        uint level,
        IntPtr printerEnum,
        uint bufferSize,
        out uint bytesNeeded,
        out uint printersReturned);
}
