using UTech.Application.Abstractions;
using UTech.Application.Features.Identity;
using UTech.Application.Features.Settings;
using UTech.Desktop.Features.Settings;
using UTech.Desktop.Resources;
using UTech.Domain.Common;
using UTech.Domain.Identity;

namespace UTech.Desktop.Tests.Settings;

public sealed class ShopProfileViewModelTests
{
    [Fact]
    public async Task Initialize_LoadsShopProfile()
    {
        var store = new MemoryShopProfileStore
        {
            Profile = new ShopProfile(
                "Boutique",
                "Rue 1",
                "034",
                "NIF",
                "STAT",
                "Merci",
                500,
                true,
                3)
        };
        var viewModel = CreateViewModel(store);

        await viewModel.InitializeAsync(TestContext.Current.CancellationToken);

        Assert.Equal("Boutique", viewModel.ShopName);
        Assert.Equal("Rue 1", viewModel.Address);
        Assert.Equal("Merci", viewModel.TicketFooter);
        Assert.Equal(500, viewModel.MaxSellerDiscountBp);
        Assert.True(viewModel.AllowNegativeStock);
        Assert.Equal(3, viewModel.LowStockDefault);
    }

    [Fact]
    public async Task Save_PersistsEditedProfile()
    {
        var store = new MemoryShopProfileStore();
        var viewModel = CreateViewModel(store);
        await viewModel.InitializeAsync(TestContext.Current.CancellationToken);
        viewModel.ShopName = "Nouvelle boutique";
        viewModel.TicketFooter = "Nouveau pied";
        viewModel.MaxSellerDiscountBp = 250;

        await viewModel.SaveCommand.ExecuteAsync(null);

        Assert.Equal("Nouvelle boutique", store.Profile.ShopName);
        Assert.Equal("Nouveau pied", store.Profile.TicketFooter);
        Assert.Equal(250, store.Profile.MaxSellerDiscountBp);
        Assert.Equal(Strings.ShopProfileSaved, viewModel.SuccessMessage);
    }

    [Fact]
    public void MaxSellerDiscountPercent_ConvertsToBasisPoints()
    {
        var viewModel = CreateViewModel(new MemoryShopProfileStore());

        viewModel.MaxSellerDiscountPercent = 2.5m;

        Assert.Equal(250, viewModel.MaxSellerDiscountBp);
        Assert.Equal(2.5m, viewModel.MaxSellerDiscountPercent);

        viewModel.MaxSellerDiscountPercent = 101m;

        Assert.Equal(250, viewModel.MaxSellerDiscountBp);
    }

    private static ShopProfileViewModel CreateViewModel(MemoryShopProfileStore store) =>
        new(new ShopProfileHandler(store, new AllowAllAuthorizationService()));

    private sealed class MemoryShopProfileStore : IShopProfileStore
    {
        public ShopProfile Profile { get; set; } = new("U-tech", null, null, null, null);

        public Task<ShopProfile> GetAsync(CancellationToken cancellationToken) =>
            Task.FromResult(Profile);

        public Task SaveAsync(ShopProfile profile, CancellationToken cancellationToken)
        {
            Profile = profile;
            return Task.CompletedTask;
        }
    }

    private sealed class AllowAllAuthorizationService : IAuthorizationService
    {
        public Result Ensure(Permission permission) => Result.Success();
    }
}
