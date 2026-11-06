using UTech.Application.Abstractions;

namespace UTech.Infrastructure.Printing;

public sealed class WindowsPrinterCatalog : IInstalledPrinterCatalog
{
    private readonly IWinspoolApi _winspool;

    public WindowsPrinterCatalog()
        : this(new NativeWinspoolApi())
    {
    }

    internal WindowsPrinterCatalog(IWinspoolApi winspool) =>
        _winspool = winspool ?? throw new ArgumentNullException(nameof(winspool));

    public IReadOnlyList<string> GetInstalledPrinters() =>
        _winspool.EnumPrinters()
            .Order(StringComparer.CurrentCultureIgnoreCase)
            .ToArray();
}
