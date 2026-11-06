using UTech.Application.Abstractions;
using UTech.Application.Authorization;
using UTech.Application.Features.Catalog;
using UTech.Application.Features.Sales;
using UTech.Desktop.Features.Catalog;
using UTech.Desktop.Features.Sales;
using UTech.Domain.Catalog;
using UTech.Domain.Common;
using UTech.Domain.Identity;

namespace UTech.Desktop.Tests.Sales;

public sealed class PosCartViewModelTests
{
    [Fact]
    public async Task Cart_BR04_AddsVariantUsesOverridePriceAndEnforcesSellerDiscountLimit()
    {
        var productList = CreateProductList();
        await productList.InitializeAsync(TestContext.Current.CancellationToken);
        var user = new TestCurrentUser(Role.Seller);
        var cart = new PosCartViewModel(
            productList,
            new GetCartDiscountPolicyHandler(
                new MemoryCartDiscountPolicyStore(500),
                new AuthorizationService(user),
                user));
        await cart.InitializeAsync(TestContext.Current.CancellationToken);
        cart.AddSelectedVariantCommand.Execute(null);

        Assert.False(cart.IsEmpty);
        Assert.Equal(30_000, cart.SubtotalAriary);
        Assert.Equal(30_000, cart.TotalAriary);

        var line = Assert.Single(cart.Lines);
        Assert.Equal(30_000, line.UnitPriceAriary);
        cart.IncreaseLineCommand.Execute(line);
        Assert.Equal(2, line.Quantity);
        Assert.Equal(60_000, cart.SubtotalAriary);

        cart.GlobalDiscountBasisPoints = 500;
        Assert.Equal(3_000, cart.TotalDiscountAriary);
        Assert.Equal(57_000, cart.TotalAriary);

        line.DiscountBasisPoints = 1;
        Assert.Equal("La remise dépasse le plafond autorisé pour le Vendeur.", cart.ErrorMessage);

        cart.ClearCartCommand.Execute(null);
        Assert.True(cart.IsEmpty);
        Assert.Equal(0, cart.TotalAriary);
    }

    [Fact]
    public async Task Cart_AddingVariantCannotExceedAvailableStock()
    {
        var productList = CreateProductList();
        await productList.InitializeAsync(TestContext.Current.CancellationToken);
        var user = new TestCurrentUser(Role.Owner);
        var cart = new PosCartViewModel(
            productList,
            new GetCartDiscountPolicyHandler(
                new MemoryCartDiscountPolicyStore(0),
                new AuthorizationService(user),
                user));
        await cart.InitializeAsync(TestContext.Current.CancellationToken);

        cart.AddSelectedVariantCommand.Execute(null);
        var line = Assert.Single(cart.Lines);
        Assert.Equal(1, line.Quantity);
        cart.IncreaseLineCommand.Execute(line);
        cart.IncreaseLineCommand.Execute(line);
        Assert.Equal(3, line.Quantity);
        cart.IncreaseLineCommand.Execute(line);

        Assert.Equal(3, line.Quantity);
        Assert.Equal("La quantité demandée dépasse le stock disponible.", cart.ErrorMessage);
    }

    [Fact]
    public async Task Cart_BR03_ThreeIdenticalVariantsUseWholesalePrice()
    {
        var productList = CreateProductList();
        await productList.InitializeAsync(TestContext.Current.CancellationToken);
        var user = new TestCurrentUser(Role.Seller);
        var cart = new PosCartViewModel(
            productList,
            new GetCartDiscountPolicyHandler(
                new MemoryCartDiscountPolicyStore(0),
                new AuthorizationService(user),
                user));
        await cart.InitializeAsync(TestContext.Current.CancellationToken);
        cart.AddSelectedVariantCommand.Execute(null);

        var line = Assert.Single(cart.Lines);
        Assert.Equal(30_000, line.UnitPriceAriary);
        cart.IncreaseLineCommand.Execute(line);
        Assert.Equal(30_000, line.UnitPriceAriary);
        cart.IncreaseLineCommand.Execute(line);

        Assert.Equal(20_000, line.UnitPriceAriary);
        Assert.Equal(60_000, line.LineSubtotalAriary);
        Assert.Equal(60_000, cart.TotalAriary);
    }

    private static ProductListViewModel CreateProductList()
    {
        var user = new TestCurrentUser(Role.Seller);
        var authorization = new AuthorizationService(user);
        var store = new MemoryCatalogStore();
        return new ProductListViewModel(
            new ListProductsHandler(store, authorization),
            new ProductLifecycleHandler(store, authorization, user, new TestClock()),
            new MemoryImageStorage());
    }

    private sealed class MemoryCatalogStore : ICatalogStore, IProductLifecycleStore
    {
        public Task<CatalogOptions> GetOptionsAsync(CancellationToken cancellationToken) =>
            Task.FromResult(new CatalogOptions(
                [new CatalogCategoryOption(1, "TSH", "T-shirts", 1)],
                [new CatalogColorOption(1, "NOI", "Noir")],
                [new CatalogSizeOption(1, 1, "S", "S", 0)]));

        public Task<CatalogCreationResult> CreateProductAsync(
            CreateProductCommand command,
            long actorUserId,
            DateTime createdAtUtc,
            CancellationToken cancellationToken) =>
            Task.FromResult(new CatalogCreationResult(CatalogSaveOutcome.SequenceExhausted, null));

        public Task<PagedCatalogProducts> GetProductsAsync(
            ProductListQuery query,
            CancellationToken cancellationToken) =>
            Task.FromResult(new PagedCatalogProducts(
                [
                    new CatalogProductListItem(
                        1,
                        "TSH-0001",
                        "T-shirt coton",
                        "T-shirts",
                        ProductGender.Unisex,
                        25_000,
                        null,
                        null,
                        null,
                        1,
                        3,
                        false,
                        20_000)
                ],
                1,
                query.PageIndex,
                query.PageSize));

        public Task<IReadOnlyList<CatalogVariantItem>> GetVariantsAsync(
            long productId,
            CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<CatalogVariantItem>>(
                [new CatalogVariantItem(2, "Noir", "S", "TSH-0001-NOI-S", "2000000000000", 3, true, 30_000, 20_000)]);

        public Task<CatalogLifecycleOutcome> DeactivateProductAsync(
            long productId,
            long actorUserId,
            DateTime atUtc,
            CancellationToken cancellationToken) =>
            Task.FromResult(CatalogLifecycleOutcome.Succeeded);

        public Task<CatalogLifecycleOutcome> DeactivateVariantAsync(
            long variantId,
            long actorUserId,
            DateTime atUtc,
            CancellationToken cancellationToken) =>
            Task.FromResult(CatalogLifecycleOutcome.Succeeded);
    }

    private sealed class MemoryCartDiscountPolicyStore(int maximumDiscount)
        : ICartDiscountPolicyStore
    {
        public Task<int> GetMaximumSellerDiscountBasisPointsAsync(CancellationToken cancellationToken) =>
            Task.FromResult(maximumDiscount);
    }

    private sealed class MemoryImageStorage : IProductImageStorage
    {
        public Result<ProductImageFiles> Store(string sourcePath) =>
            Result<ProductImageFiles>.Failure(new Error("not-used", "Not used."));

        public void Delete(ProductImageFiles image)
        {
        }

        public string GetAbsolutePath(string relativePath) => relativePath;
    }

    private sealed class TestCurrentUser(Role role) : ICurrentUser
    {
        public long Id => 42;

        public Role Role { get; } = role;

        public bool MustChangePassword => false;
    }

    private sealed class TestClock : IBusinessClock
    {
        public DateTime UtcNow { get; } = new(2026, 11, 3, 8, 0, 0, DateTimeKind.Utc);

        public DateOnly Today => new(2026, 11, 3);

        public DateOnly ToBusinessDate(DateTime utc) => DateOnly.FromDateTime(utc);
    }
}
