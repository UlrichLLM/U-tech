using Microsoft.EntityFrameworkCore;
using UTech.Application.Abstractions;
using UTech.Application.Features.Printing;

namespace UTech.Infrastructure.Persistence;

public sealed class EfPrinterSettingsStore(UTechDbContext context) : IPrinterSettingsStore
{
    public async Task<PrinterSettings> GetAsync(CancellationToken cancellationToken)
    {
        var settings = await context.ShopSettings
            .AsNoTracking()
            .SingleAsync(item => item.Id == 1, cancellationToken);
        return new PrinterSettings(
            settings.PrinterName,
            settings.ReceiptColumns,
            settings.PrinterEscPosCodePageIndex,
            settings.PrinterDotNetCodePage);
    }

    public async Task SaveAsync(PrinterSettings settings, CancellationToken cancellationToken)
    {
        var savedSettings = await context.ShopSettings
            .SingleAsync(item => item.Id == 1, cancellationToken);
        savedSettings.PrinterName = settings.PrinterName;
        savedSettings.ReceiptColumns = settings.ReceiptColumns;
        savedSettings.PrinterEscPosCodePageIndex = settings.EscPosCodePageIndex;
        savedSettings.PrinterDotNetCodePage = settings.DotNetCodePage;
        await context.SaveChangesAsync(cancellationToken);
    }
}
