using UTech.Application.Features.Identity;

namespace UTech.Application.Abstractions;

public interface IShopProfileStore
{
    public Task<ShopProfile> GetAsync(CancellationToken cancellationToken);

    public Task SaveAsync(ShopProfile profile, CancellationToken cancellationToken);
}
