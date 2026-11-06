using System.ComponentModel;
using Shouldly;
using UTech.Infrastructure.Printing;

namespace UTech.Infrastructure.Tests.Printing;

public sealed class RawSpoolerTransportTests
{
    [Fact]
    public async Task Send_SuccessfulReceipt_UsesWinspoolCallsInOrder()
    {
        var winspool = new FakeWinspoolApi();
        var result = await new RawSpoolerTransport(winspool).SendAsync(
            "Thermal",
            new byte[] { 1, 2, 3 },
            TestContext.Current.CancellationToken);

        result.IsSuccess.ShouldBeTrue();
        winspool.Calls.ShouldBe(
        [
            "OpenPrinter",
            "StartDocPrinter",
            "StartPagePrinter",
            "WritePrinter",
            "EndPagePrinter",
            "EndDocPrinter",
            "ClosePrinter"
        ]);
    }

    [Fact]
    public async Task Send_WriteFails_ClosesPageDocumentAndPrinterHandle()
    {
        var winspool = new FakeWinspoolApi { FailedCall = "WritePrinter" };
        var result = await new RawSpoolerTransport(winspool).SendAsync(
            "Thermal",
            new byte[] { 1, 2, 3 },
            TestContext.Current.CancellationToken);

        result.IsSuccess.ShouldBeFalse();
        result.Error.Code.ShouldBe("Printer.Unavailable");
        winspool.Calls.ShouldBe(
        [
            "OpenPrinter",
            "StartDocPrinter",
            "StartPagePrinter",
            "WritePrinter",
            "EndPagePrinter",
            "EndDocPrinter",
            "ClosePrinter"
        ]);
    }

    [Fact]
    public async Task Send_OpenFails_ReturnsStablePrinterErrorWithoutClosingUnopenedHandle()
    {
        var winspool = new FakeWinspoolApi { FailedCall = "OpenPrinter" };
        var result = await new RawSpoolerTransport(winspool).SendAsync(
            "Thermal",
            new byte[] { 1 },
            TestContext.Current.CancellationToken);

        result.IsSuccess.ShouldBeFalse();
        result.Error.Code.ShouldBe("Printer.Unavailable");
        winspool.Calls.ShouldBe(["OpenPrinter"]);
    }

    [Fact]
    public async Task Send_WindowsCallThrows_ReturnsStableErrorAndClosesOpenHandles()
    {
        var winspool = new FakeWinspoolApi { ThrowAt = "StartPagePrinter" };
        var result = await new RawSpoolerTransport(winspool).SendAsync(
            "Thermal",
            new byte[] { 1, 2, 3 },
            TestContext.Current.CancellationToken);

        result.IsSuccess.ShouldBeFalse();
        result.Error.Code.ShouldBe("Printer.Unavailable");
        winspool.Calls.ShouldBe(
        [
            "OpenPrinter",
            "StartDocPrinter",
            "StartPagePrinter",
            "EndDocPrinter",
            "ClosePrinter"
        ]);
    }

    [Fact]
    public void Catalog_EnumeratesPrintersThroughWinspoolAndSortsNames()
    {
        var winspool = new FakeWinspoolApi
        {
            PrinterNames = ["Zebra", "Brother", "Epson"]
        };

        new WindowsPrinterCatalog(winspool).GetInstalledPrinters()
            .ShouldBe(["Brother", "Epson", "Zebra"]);
        winspool.Calls.ShouldBe(["EnumPrinters"]);
    }

    private sealed class FakeWinspoolApi : IWinspoolApi
    {
        public List<string> Calls { get; } = [];

        public string? FailedCall { get; init; }

        public string? ThrowAt { get; init; }

        public int LastError => 5;

        public IReadOnlyList<string> PrinterNames { get; init; } = [];

        public bool OpenPrinter(string printerName, out IntPtr printerHandle)
        {
            Calls.Add(nameof(OpenPrinter));
            printerHandle = new IntPtr(7);
            return FailedCall != nameof(OpenPrinter);
        }

        public uint StartDocPrinter(IntPtr printerHandle, string documentName, string dataType)
        {
            Calls.Add(nameof(StartDocPrinter));
            return FailedCall == nameof(StartDocPrinter) ? 0U : 1U;
        }

        public bool StartPagePrinter(IntPtr printerHandle)
        {
            Calls.Add(nameof(StartPagePrinter));
            if (ThrowAt == nameof(StartPagePrinter))
            {
                throw new Win32Exception(LastError);
            }

            return FailedCall != nameof(StartPagePrinter);
        }

        public bool WritePrinter(IntPtr printerHandle, byte[] data, out uint bytesWritten)
        {
            Calls.Add(nameof(WritePrinter));
            bytesWritten = checked((uint)data.Length);
            return FailedCall != nameof(WritePrinter);
        }

        public bool EndPagePrinter(IntPtr printerHandle)
        {
            Calls.Add(nameof(EndPagePrinter));
            return true;
        }

        public bool EndDocPrinter(IntPtr printerHandle)
        {
            Calls.Add(nameof(EndDocPrinter));
            return true;
        }

        public bool ClosePrinter(IntPtr printerHandle)
        {
            Calls.Add(nameof(ClosePrinter));
            return true;
        }

        public IReadOnlyList<string> EnumPrinters()
        {
            Calls.Add(nameof(EnumPrinters));
            return PrinterNames;
        }
    }
}
