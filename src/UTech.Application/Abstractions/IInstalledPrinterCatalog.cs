namespace UTech.Application.Abstractions;

public interface IInstalledPrinterCatalog
{
    public IReadOnlyList<string> GetInstalledPrinters();
}
