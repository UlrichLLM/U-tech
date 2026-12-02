using Microsoft.EntityFrameworkCore;
using UTech.Application.Abstractions;
using UTech.Application.Features.Identity;

namespace UTech.Infrastructure.Persistence;

public sealed class EfShopProfileStore(UTechDbContext context) : IShopProfileStore
{
    public async Task<ShopProfile> GetAsync(CancellationToken cancellationToken)
    {
        var settings = await context.ShopSettings.AsNoTracking()
            .SingleAsync(item => item.Id == 1, cancellationToken);
        return new ShopProfile(
            settings.ShopName,
            settings.Address,
            settings.Phone,
            settings.Nif,
            settings.Stat,
            settings.TicketFooter,
            settings.MaxSellerDiscountBp,
            settings.AllowNegativeStock,
            settings.LowStockDefault);
    }

    public async Task SaveAsync(ShopProfile profile, CancellationToken cancellationToken)
    {
        var settings = await context.ShopSettings
            .SingleAsync(item => item.Id == 1, cancellationToken);
        settings.ShopName = profile.ShopName;
        settings.Address = profile.Address;
        settings.Phone = profile.Phone;
        settings.Nif = profile.Nif;
        settings.Stat = profile.Stat;
        settings.TicketFooter = profile.TicketFooter;
        settings.MaxSellerDiscountBp = profile.MaxSellerDiscountBp;
        settings.AllowNegativeStock = profile.AllowNegativeStock;
        settings.LowStockDefault = profile.LowStockDefault;
        await context.SaveChangesAsync(cancellationToken);
    }
}
