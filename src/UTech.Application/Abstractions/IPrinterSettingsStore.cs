using UTech.Application.Features.Printing;

namespace UTech.Application.Abstractions;

public interface IPrinterSettingsStore
{
    public Task<PrinterSettings> GetAsync(CancellationToken cancellationToken);

    public Task SaveAsync(PrinterSettings settings, CancellationToken cancellationToken);
}
