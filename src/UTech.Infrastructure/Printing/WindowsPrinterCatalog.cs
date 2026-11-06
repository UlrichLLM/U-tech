using System.Printing;
using UTech.Application.Abstractions;

namespace UTech.Infrastructure.Printing;

public sealed class WindowsPrinterCatalog : IInstalledPrinterCatalog
{
    public IReadOnlyList<string> GetInstalledPrinters()
    {
        using var server = new LocalPrintServer();
        return server.GetPrintQueues()
            .Select(queue =>
            {
                var name = queue.Name;
                queue.Dispose();
                return name;
            })
            .Order(StringComparer.CurrentCultureIgnoreCase)
            .ToArray();
    }
}
