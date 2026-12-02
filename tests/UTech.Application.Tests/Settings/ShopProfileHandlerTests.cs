using Shouldly;
using UTech.Application.Abstractions;
using UTech.Application.Authorization;
using UTech.Application.Features.Identity;
using UTech.Application.Features.Settings;
using UTech.Domain.Identity;

namespace UTech.Application.Tests.Settings;

public sealed class ShopProfileHandlerTests
{
    [Fact]
    public async Task Save_SellerIsRefusedBeforeStoreWrite()
    {
        var store = new TestShopProfileStore();
        var handler = CreateHandler(store, Role.Seller);

        var result = await handler.SaveAsync(CreateProfile(), CancellationToken.None);

        result.IsSuccess.ShouldBeFalse();
        result.Error.Code.ShouldBe("Auth.Forbidden");
        store.SaveCount.ShouldBe(0);
    }

    [Fact]
    public async Task Save_OwnerPersistsTrimmedValues()
    {
        var store = new TestShopProfileStore();
        var handler = CreateHandler(store, Role.Owner);

        var result = await handler.SaveAsync(
            CreateProfile() with
            {
                ShopName = "  U-tech  ",
                Address = "  Rue 1  ",
                TicketFooter = "  Merci  "
            },
            CancellationToken.None);

        result.IsSuccess.ShouldBeTrue();
        store.Saved.ShouldNotBeNull();
        store.Saved.ShopName.ShouldBe("U-tech");
        store.Saved.Address.ShouldBe("Rue 1");
        store.Saved.TicketFooter.ShouldBe("Merci");
    }

    [Fact]
    public async Task Save_OwnerCanClearOptionalValues()
    {
        var store = new TestShopProfileStore();
        var handler = CreateHandler(store, Role.Owner);

        var result = await handler.SaveAsync(
            CreateProfile() with
            {
                Address = " ",
                Phone = null,
                Nif = "",
                Stat = "   ",
                TicketFooter = "\n"
            },
            CancellationToken.None);

        result.IsSuccess.ShouldBeTrue();
        store.Saved.ShouldNotBeNull();
        store.Saved.Address.ShouldBeNull();
        store.Saved.Phone.ShouldBeNull();
        store.Saved.Nif.ShouldBeNull();
        store.Saved.Stat.ShouldBeNull();
        store.Saved.TicketFooter.ShouldBeNull();
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task Save_BlankShopNameIsRejected(string shopName)
    {
        var store = new TestShopProfileStore();
        var handler = CreateHandler(store, Role.Owner);

        var result = await handler.SaveAsync(
            CreateProfile() with { ShopName = shopName },
            CancellationToken.None);

        result.IsSuccess.ShouldBeFalse();
        result.Error.Code.ShouldBe("Settings.InvalidShopProfile");
        store.SaveCount.ShouldBe(0);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(10_001)]
    public async Task Save_InvalidDiscountIsRejected(int discount)
    {
        var store = new TestShopProfileStore();
        var handler = CreateHandler(store, Role.Owner);

        var result = await handler.SaveAsync(
            CreateProfile() with { MaxSellerDiscountBp = discount },
            CancellationToken.None);

        result.IsSuccess.ShouldBeFalse();
        result.Error.Code.ShouldBe("Settings.InvalidShopProfile");
        store.SaveCount.ShouldBe(0);
    }

    [Fact]
    public async Task Save_TooLongFooterIsRejected()
    {
        var store = new TestShopProfileStore();
        var handler = CreateHandler(store, Role.Owner);

        var result = await handler.SaveAsync(
            CreateProfile() with { TicketFooter = new string('a', 501) },
            CancellationToken.None);

        result.IsSuccess.ShouldBeFalse();
        result.Error.Code.ShouldBe("Settings.InvalidShopProfile");
        store.SaveCount.ShouldBe(0);
    }

    private static ShopProfile CreateProfile() =>
        new("U-tech", null, null, null, null, null, 0, false, 2);

    private static ShopProfileHandler CreateHandler(TestShopProfileStore store, Role role) =>
        new(store, new AuthorizationService(new TestCurrentUser(role)));

    private sealed class TestCurrentUser(Role role) : ICurrentUser
    {
        public long Id => 42;

        public Role Role { get; } = role;

        public bool MustChangePassword => false;
    }

    private sealed class TestShopProfileStore : IShopProfileStore
    {
        public ShopProfile? Saved { get; private set; }

        public int SaveCount { get; private set; }

        public Task<ShopProfile> GetAsync(CancellationToken cancellationToken) =>
            Task.FromResult(Saved ?? CreateProfile());

        public Task SaveAsync(ShopProfile profile, CancellationToken cancellationToken)
        {
            SaveCount++;
            Saved = profile;
            return Task.CompletedTask;
        }
    }
}
