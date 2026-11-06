using Shouldly;
using UTech.Application.Abstractions;
using UTech.Application.Authorization;
using UTech.Application.Features.Catalog;
using UTech.Domain.Catalog;
using UTech.Domain.Identity;

namespace UTech.Application.Tests.Catalog;

public sealed class ListProductsHandlerTests
{
    [Theory]
    [InlineData(Role.Owner, true)]
    [InlineData(Role.Seller, false)]
    public async Task Execute_WhenCatalogIsRequested_AuthorizesAndHidesCostForSeller(
        Role role,
        bool expectedCostVisibility)
    {
        var currentUser = new TestCurrentUser(role);
        var store = new MemoryCatalogStore();
        var handler = new ListProductsHandler(
            store,
            new AuthorizationService(currentUser));

        var result = await handler.ExecuteAsync(
            new ProductListQuery(),
            TestContext.Current.CancellationToken);

        result.IsSuccess.ShouldBeTrue();
        store.LastQuery.ShouldBe(new ProductListQuery());
        result.Value.Items.Single().CostPriceAr.HasValue.ShouldBe(expectedCostVisibility);
    }

    [Fact]
    public async Task Execute_WhenSellerIsNotAuthenticated_IsForbiddenWithoutStoreRead()
    {
        var currentUser = new TestCurrentUser(Role.Seller) { Id = 0 };
        var store = new MemoryCatalogStore();
        var handler = new ListProductsHandler(
            store,
            new AuthorizationService(currentUser));

        var result = await handler.ExecuteAsync(
            new ProductListQuery(),
            TestContext.Current.CancellationToken);

        result.IsSuccess.ShouldBeFalse();
        result.Error.Code.ShouldBe("Auth.Forbidden");
        store.LastQuery.ShouldBeNull();
    }

    [Fact]
    public async Task Execute_WhenPageParametersAreInvalid_RejectsQuery()
    {
        var currentUser = new TestCurrentUser(Role.Owner);
        var store = new MemoryCatalogStore();
        var handler = new ListProductsHandler(
            store,
            new AuthorizationService(currentUser));

        var result = await handler.ExecuteAsync(
            new ProductListQuery(PageIndex: -1, PageSize: 1_000),
            TestContext.Current.CancellationToken);

        result.IsSuccess.ShouldBeFalse();
        result.Error.Code.ShouldBe("Catalog.Product.InvalidPage");
        store.LastQuery.ShouldBeNull();
    }

    private sealed class MemoryCatalogStore : ICatalogStore
    {
        public ProductListQuery? LastQuery { get; private set; }

        public Task<CatalogOptions> GetOptionsAsync(CancellationToken cancellationToken) =>
            Task.FromResult(new CatalogOptions([], [], []));

        public Task<CatalogCreationResult> CreateProductAsync(
            CreateProductCommand command,
            long actorUserId,
            DateTime createdAtUtc,
            CancellationToken cancellationToken) =>
            Task.FromResult(new CatalogCreationResult(CatalogSaveOutcome.SequenceExhausted, null));

        public Task<PagedCatalogProducts> GetProductsAsync(
            ProductListQuery query,
            CancellationToken cancellationToken)
        {
            LastQuery = query;
            return Task.FromResult(new PagedCatalogProducts(
                [
                    new CatalogProductListItem(
                        1,
                        "TSH-0001",
                        "T-shirt coton",
                        "T-shirts",
                        ProductGender.Unisex,
                        25_000,
                        12_000,
                        "images/products/product.jpg",
                        "images/products/product-thumb.jpg",
                        3,
                        12,
                        true,
                        20_000)
                ],
                1,
                query.PageIndex,
                query.PageSize));
        }
    }

    private sealed class TestCurrentUser(Role role) : ICurrentUser
    {
        public long Id { get; init; } = 42;

        public Role Role { get; } = role;

        public bool MustChangePassword => false;
    }
}
