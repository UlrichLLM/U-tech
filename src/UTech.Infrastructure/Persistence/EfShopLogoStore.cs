using Microsoft.EntityFrameworkCore;
using UTech.Application.Abstractions;

namespace UTech.Infrastructure.Persistence;

public sealed class EfShopLogoStore(UTechDbContext context) : IShopLogoStore
{
    public async Task<byte[]?> GetAsync(CancellationToken cancellationToken) =>
        await context.ShopSettings.AsNoTracking()
            .Where(settings => settings.Id == 1)
            .Select(settings => settings.InvoiceLogoBytes)
            .SingleAsync(cancellationToken);

    public async Task SaveAsync(byte[]? logoBytes, CancellationToken cancellationToken)
    {
        var settings = await context.ShopSettings.SingleAsync(
            item => item.Id == 1,
            cancellationToken);
        settings.InvoiceLogoBytes = logoBytes?.ToArray();
        await context.SaveChangesAsync(cancellationToken);
    }
}
