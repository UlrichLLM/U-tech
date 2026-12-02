using Shouldly;
using UTech.Application.Features.Identity;
using UTech.Infrastructure.Persistence;
using UTech.Infrastructure.Tests.Support;

namespace UTech.Infrastructure.Tests.Settings;

public sealed class EfShopProfileStoreTests
{
    [Fact]
    public async Task Get_ReturnsSeededProfileWithTicketFooter()
    {
        await using var database = new SqliteTestDatabase();
        await database.InitializeAsync();
        await using var context = database.CreateContext();
        var store = new EfShopProfileStore(context);

        var profile = await store.GetAsync(TestContext.Current.CancellationToken);

        profile.ShopName.ShouldBe("U-tech");
        profile.TicketFooter.ShouldBe("Échange sous 7 jours avec ticket.");
        profile.MaxSellerDiscountBp.ShouldBe(0);
        profile.AllowNegativeStock.ShouldBeFalse();
        profile.LowStockDefault.ShouldBe(2);
    }

    [Fact]
    public async Task Save_PersistsAllEditableFields()
    {
        await using var database = new SqliteTestDatabase();
        await database.InitializeAsync();
        await using var context = database.CreateContext();
        var store = new EfShopProfileStore(context);
        var expected = new ShopProfile(
            "Boutique Test",
            "Rue 1",
            "034 00 000 00",
            "NIF-1",
            "STAT-1",
            "Merci de votre visite.",
            500,
            true,
            5);

        await store.SaveAsync(expected, TestContext.Current.CancellationToken);

        await using var verification = database.CreateContext();
        var saved = await new EfShopProfileStore(verification)
            .GetAsync(TestContext.Current.CancellationToken);
        saved.ShouldBe(expected);
    }
}
