using Microsoft.EntityFrameworkCore;
using Shouldly;
using UTech.Infrastructure.Persistence;
using UTech.Infrastructure.Tests.Support;

namespace UTech.Infrastructure.Tests.Persistence;

public sealed class EfCartDiscountPolicyStoreTests
{
    [Fact]
    public async Task GetMaximumSellerDiscountBasisPointsAsync_ReadsConfiguredShopPolicy()
    {
        await using var database = new SqliteTestDatabase();
        await database.InitializeAsync();
        await using var context = database.CreateContext();
        var settings = await context.ShopSettings.SingleAsync(TestContext.Current.CancellationToken);
        settings.MaxSellerDiscountBp = 750;
        await context.SaveChangesAsync(TestContext.Current.CancellationToken);

        var result = await new EfCartDiscountPolicyStore(context)
            .GetMaximumSellerDiscountBasisPointsAsync(TestContext.Current.CancellationToken);

        result.ShouldBe(750);
    }
}
