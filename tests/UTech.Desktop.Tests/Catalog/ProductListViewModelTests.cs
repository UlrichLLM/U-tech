using UTech.Application.Abstractions;
using UTech.Application.Authorization;
using UTech.Application.Features.Catalog;
using UTech.Desktop.Features.Catalog;
using UTech.Desktop.Resources;
using UTech.Domain.Catalog;
using UTech.Domain.Common;
using UTech.Domain.Identity;

namespace UTech.Desktop.Tests.Catalog;

public sealed class ProductListViewModelTests
{
    [Fact]
    public async Task InitializeAndSearch_LoadsOptionsProductsAndResolvesThumbnailPath()
    {
        var store = new MemoryCatalogStore();
        var viewModel = CreateViewModel(store);

        await viewModel.InitializeAsync(TestContext.Current.CancellationToken);

        Assert.Single(viewModel.Categories);
        Assert.Single(viewModel.Products);
        Assert.Equal("data/images/products/item-thumb.jpg", viewModel.Products[0].ThumbnailPath);
        Assert.Equal(2, viewModel.PageCount);
        Assert.Contains("25", viewModel.PageStatus, StringComparison.Ordinal);

        viewModel.SearchText = "TSH-0001";
        await WaitForQueryAsync(
            store,
            query => query.SearchText == "TSH-0001",
            TestContext.Current.CancellationToken);

        Assert.Equal("TSH-0001", store.LastQuery!.SearchText);
        Assert.Equal(0, store.LastQuery.PageIndex);
    }

    [Fact]
    public async Task FiltersAndPageNavigation_AreIncludedInCatalogQuery()
    {
        var store = new MemoryCatalogStore();
        var viewModel = CreateViewModel(store);
        await viewModel.InitializeAsync(TestContext.Current.CancellationToken);
        viewModel.SelectedCategory = viewModel.Categories[0];
        viewModel.SelectedGender = ProductGender.Unisex;
        viewModel.SelectedColor = viewModel.Colors[0];
        viewModel.SelectedSize = viewModel.Sizes[0];
        viewModel.LowStockOnly = true;
        await WaitForQueryAsync(
            store,
            query => query.CategoryId == 1
                && query.Gender == ProductGender.Unisex
                && query.ColorId == 1
                && query.SizeId == 1
                && query.LowStockOnly,
            TestContext.Current.CancellationToken);

        Assert.Equal(1, store.LastQuery!.CategoryId);
        Assert.Equal(ProductGender.Unisex, store.LastQuery.Gender);
        Assert.Equal(1, store.LastQuery.ColorId);
        Assert.Equal(1, store.LastQuery.SizeId);
        Assert.True(store.LastQuery.LowStockOnly);

        await viewModel.NextPageCommand.ExecuteAsync(null);

        Assert.Equal(1, store.LastQuery.PageIndex);
    }

    private static async Task WaitForQueryAsync(
        MemoryCatalogStore store,
        Func<ProductListQuery, bool> predicate,
        CancellationToken cancellationToken)
    {
        for (var attempt = 0; attempt < 500; attempt++)
        {
            if (store.LastQuery is { } query && predicate(query))
            {
                return;
            }

            await Task.Delay(10, cancellationToken);
        }

        Assert.Fail("The expected catalog query was not issued.");
    }

    [Fact]
    public async Task DeactivationCommands_RequireConfirmationAndKeepVariantHistoryVisibleToStore()
    {
        var store = new MemoryCatalogStore();
        var viewModel = CreateViewModel(store);
        await viewModel.InitializeAsync(TestContext.Current.CancellationToken);
        await Task.Delay(50, TestContext.Current.CancellationToken);

        Assert.Single(viewModel.Variants);
        Assert.False(viewModel.DeactivateSelectedProductCommand.CanExecute(null));
        viewModel.ConfirmDeactivation = true;
        Assert.True(viewModel.DeactivateSelectedProductCommand.CanExecute(null));

        await viewModel.DeactivateSelectedProductCommand.ExecuteAsync(null);

        Assert.Equal(1, store.DeactivatedProductId);
        Assert.Empty(viewModel.Products);
        Assert.Equal(Strings.CatalogProductDeactivated, viewModel.SuccessMessage);
    }

    private static ProductListViewModel CreateViewModel(MemoryCatalogStore store)
    {
        var currentUser = new TestCurrentUser();
        var authorization = new AuthorizationService(currentUser);
        return new ProductListViewModel(
            new ListProductsHandler(store, authorization),
            new ProductLifecycleHandler(store, authorization, currentUser, new TestClock()),
            new MemoryImageStorage());
    }

    private sealed class MemoryCatalogStore : ICatalogStore, IProductLifecycleStore
    {
        public ProductListQuery? LastQuery { get; private set; }

        public long? DeactivatedProductId { get; private set; }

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
            CancellationToken cancellationToken)
        {
            LastQuery = query;
            if (DeactivatedProductId is not null)
            {
                return Task.FromResult(new PagedCatalogProducts([], 0, query.PageIndex, query.PageSize));
            }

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
                        "images/products/item.jpg",
                        "images/products/item-thumb.jpg",
                        1,
                        0,
                        true,
                        20_000)
                ],
                25,
                query.PageIndex,
                query.PageSize));
        }

        public Task<IReadOnlyList<CatalogVariantItem>> GetVariantsAsync(
            long productId,
            CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<CatalogVariantItem>>(
                [new CatalogVariantItem(2, "Noir", "S", "TSH-0001-NOI-S", "2000000000000", 0, true, 30_000, 20_000)]);

        public Task<CatalogLifecycleOutcome> DeactivateProductAsync(
            long productId,
            long actorUserId,
            DateTime atUtc,
            CancellationToken cancellationToken)
        {
            DeactivatedProductId = productId;
            return Task.FromResult(CatalogLifecycleOutcome.Succeeded);
        }

        public Task<CatalogLifecycleOutcome> DeactivateVariantAsync(
            long variantId,
            long actorUserId,
            DateTime atUtc,
            CancellationToken cancellationToken) =>
            Task.FromResult(CatalogLifecycleOutcome.Succeeded);
    }

    private sealed class MemoryImageStorage : IProductImageStorage
    {
        public Result<ProductImageFiles> Store(string sourcePath) =>
            Result<ProductImageFiles>.Failure(new Error("not-used", "Not used."));

        public void Delete(ProductImageFiles image)
        {
        }

        public string GetAbsolutePath(string relativePath) => $"data/{relativePath}";
    }

    private sealed class TestCurrentUser : ICurrentUser
    {
        public long Id => 42;

        public Role Role => Role.Owner;

        public bool MustChangePassword => false;
    }

    private sealed class TestClock : IBusinessClock
    {
        public DateTime UtcNow { get; } = new(2026, 11, 3, 8, 0, 0, DateTimeKind.Utc);

        public DateOnly Today => new(2026, 11, 3);

        public DateOnly ToBusinessDate(DateTime utc) => DateOnly.FromDateTime(utc);
    }
}
