using Shouldly;
using UTech.Application.Abstractions;
using UTech.Application.Authorization;
using UTech.Application.Features.Invoices;
using UTech.Domain.Identity;

namespace UTech.Application.Tests.Invoices;

public sealed class ShopLogoHandlerTests
{
    private static readonly byte[] Png =
        Convert.FromBase64String("iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAIAAACQd1PeAAAADUlEQVR4nGP4z8AAAAMBAQDJ/pLvAAAAAElFTkSuQmCC");

    [Fact]
    public async Task Save_WhenOwnerProvidesPng_PersistsLogoBytes()
    {
        var store = new MemoryShopLogoStore();
        var handler = CreateHandler(store, Role.Owner);

        var result = await handler.SaveAsync(Png, TestContext.Current.CancellationToken);

        result.IsSuccess.ShouldBeTrue();
        store.LogoBytes.ShouldBe(Png);
    }

    [Fact]
    public async Task Save_WhenSellerAttemptsConfiguration_IsForbidden()
    {
        var store = new MemoryShopLogoStore();
        var handler = CreateHandler(store, Role.Seller);

        var result = await handler.SaveAsync(Png, TestContext.Current.CancellationToken);

        result.IsSuccess.ShouldBeFalse();
        result.Error.Code.ShouldBe("Auth.Forbidden");
        store.LogoBytes.ShouldBeNull();
    }

    [Theory]
    [InlineData(new byte[] { 1, 2, 3 })]
    [InlineData(new byte[0])]
    public async Task Save_WhenImageIsUnsupported_RejectsWithoutPersisting(byte[] bytes)
    {
        var store = new MemoryShopLogoStore();
        var handler = CreateHandler(store, Role.Owner);

        var result = await handler.SaveAsync(bytes, TestContext.Current.CancellationToken);

        result.IsSuccess.ShouldBeFalse();
        result.Error.Code.ShouldBe("Invoice.InvalidShopLogo");
        store.LogoBytes.ShouldBeNull();
    }

    private static ShopLogoHandler CreateHandler(IShopLogoStore store, Role role) =>
        new(store, new AuthorizationService(new TestCurrentUser(role)));

    private sealed class TestCurrentUser(Role role) : ICurrentUser
    {
        public long Id => 42;

        public Role Role { get; } = role;

        public bool MustChangePassword => false;
    }

    private sealed class MemoryShopLogoStore : IShopLogoStore
    {
        public byte[]? LogoBytes { get; private set; }

        public Task<byte[]?> GetAsync(CancellationToken cancellationToken) =>
            Task.FromResult(LogoBytes?.ToArray());

        public Task SaveAsync(byte[]? logoBytes, CancellationToken cancellationToken)
        {
            LogoBytes = logoBytes?.ToArray();
            return Task.CompletedTask;
        }
    }
}
