using Microsoft.EntityFrameworkCore;
using UTech.Application.Abstractions;

namespace UTech.Infrastructure.Persistence;

public sealed class EfCartDiscountPolicyStore(UTechDbContext context) : ICartDiscountPolicyStore
{
    public Task<int> GetMaximumSellerDiscountBasisPointsAsync(CancellationToken cancellationToken) =>
        context.ShopSettings.AsNoTracking()
            .Where(settings => settings.Id == 1)
            .Select(settings => settings.MaxSellerDiscountBp)
            .SingleAsync(cancellationToken);
}
