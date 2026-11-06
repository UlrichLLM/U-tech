using Shouldly;
using UTech.Application.Abstractions;
using UTech.Application.Authorization;
using UTech.Application.Features.Catalog;
using UTech.Domain.Catalog;
using UTech.Domain.Common;
using UTech.Domain.Identity;

namespace UTech.Application.Tests.Catalog;

public sealed class CreateProductHandlerTests
{
    private static readonly DateTime AtUtc = new(2026, 11, 3, 8, 0, 0, DateTimeKind.Utc);

    [Fact]
    public async Task Execute_WhenOwnerSubmitsValidProduct_PersistsNormalizedDraft()
    {
        var store = new MemoryCatalogStore();
        var handler = CreateHandler(store, Role.Owner);

        var result = await handler.ExecuteAsync(
            ValidCommand() with { Name = "  T-shirt coton  ", Description = "  Col rond  " },
            TestContext.Current.CancellationToken);

        result.IsSuccess.ShouldBeTrue();
        store.SavedCommand!.Name.ShouldBe("T-shirt coton");
        store.SavedCommand.Description.ShouldBe("Col rond");
        store.SavedCommand.WholesalePriceAr.ShouldBe(20_000);
        store.ActorUserId.ShouldBe(7);
        store.CreatedAtUtc.ShouldBe(AtUtc);
        result.Value.Code.ShouldBe("TSH-0001");
    }

    [Fact]
    public async Task Execute_WhenImageIsSelected_PersistsRelativeImagePaths()
    {
        var store = new MemoryCatalogStore();
        var images = new MemoryProductImageStorage();
        var handler = CreateHandler(store, Role.Owner, images);

        var result = await handler.ExecuteAsync(
            ValidCommand(),
            TestContext.Current.CancellationToken,
            "source.png");

        result.IsSuccess.ShouldBeTrue();
        images.StoredSourcePath.ShouldBe("source.png");
        store.SavedCommand!.Images!.ImagePath.ShouldBe("images/products/product.jpg");
        store.SavedCommand.Images.ThumbnailPath.ShouldBe("images/products/product-thumb.jpg");
        images.DeletedImage.ShouldBeNull();
    }

    [Fact]
    public async Task Execute_WhenCatalogSaveFails_DeletesStoredImage()
    {
        var store = new MemoryCatalogStore { Outcome = CatalogSaveOutcome.InvalidCategory };
        var images = new MemoryProductImageStorage();
        var handler = CreateHandler(store, Role.Owner, images);

        var result = await handler.ExecuteAsync(
            ValidCommand(),
            TestContext.Current.CancellationToken,
            "source.png");

        result.IsSuccess.ShouldBeFalse();
        images.DeletedImage.ShouldBe(new ProductImageFiles(
            "images/products/product.jpg",
            "images/products/product-thumb.jpg"));
    }

    [Fact]
    public async Task Execute_WhenSellerAttemptsCreation_IsForbiddenWithoutStoreWrite()
    {
        var store = new MemoryCatalogStore();
        var images = new MemoryProductImageStorage();
        var handler = CreateHandler(store, Role.Seller, images);

        var result = await handler.ExecuteAsync(
            ValidCommand(),
            TestContext.Current.CancellationToken,
            "source.png");

        result.IsSuccess.ShouldBeFalse();
        result.Error.Code.ShouldBe("Auth.Forbidden");
        store.SavedCommand.ShouldBeNull();
        images.StoredSourcePath.ShouldBeNull();
    }

    [Fact]
    public async Task GetOptions_WhenSellerAttemptsCatalogManagement_IsForbidden()
    {
        var store = new MemoryCatalogStore();
        var handler = CreateHandler(store, Role.Seller);

        var result = await handler.GetOptionsAsync(TestContext.Current.CancellationToken);

        result.IsSuccess.ShouldBeFalse();
        result.Error.Code.ShouldBe("Auth.Forbidden");
        store.OptionsRead.ShouldBeFalse();
    }

    [Theory]
    [InlineData("")]
    [InlineData("  ")]
    public async Task Execute_WhenNameIsEmpty_IsRejected(string name)
    {
        var store = new MemoryCatalogStore();
        var handler = CreateHandler(store, Role.Owner);

        var result = await handler.ExecuteAsync(
            ValidCommand() with { Name = name },
            TestContext.Current.CancellationToken);

        result.IsSuccess.ShouldBeFalse();
        result.Error.Code.ShouldBe("Catalog.Product.InvalidInput");
        store.SavedCommand.ShouldBeNull();
    }

    [Fact]
    public async Task Execute_WhenVariantCombinationIsDuplicated_IsRejected()
    {
        var store = new MemoryCatalogStore();
        var handler = CreateHandler(store, Role.Owner);

        var result = await handler.ExecuteAsync(
            ValidCommand() with
            {
                Variants =
                [
                    new ProductVariantRequest(1, 2, null),
                    new ProductVariantRequest(1, 2, 30_000)
                ]
            },
            TestContext.Current.CancellationToken);

        result.IsSuccess.ShouldBeFalse();
        result.Error.Code.ShouldBe("Catalog.Product.InvalidInput");
        store.SavedCommand.ShouldBeNull();
    }

    [Fact]
    public async Task Execute_WhenPriceIsNegative_IsRejected()
    {
        var store = new MemoryCatalogStore();
        var handler = CreateHandler(store, Role.Owner);

        var result = await handler.ExecuteAsync(
            ValidCommand() with { SalePriceAr = -1 },
            TestContext.Current.CancellationToken);

        result.IsSuccess.ShouldBeFalse();
        store.SavedCommand.ShouldBeNull();
    }

    [Fact]
    public async Task Execute_WhenWholesalePriceIsNegative_IsRejected()
    {
        var store = new MemoryCatalogStore();
        var handler = CreateHandler(store, Role.Owner);

        var result = await handler.ExecuteAsync(
            ValidCommand() with { WholesalePriceAr = -1 },
            TestContext.Current.CancellationToken);

        result.IsSuccess.ShouldBeFalse();
        store.SavedCommand.ShouldBeNull();
    }

    private static CreateProductCommand ValidCommand() =>
        new(
            "T-shirt coton",
            null,
            1,
            ProductGender.Unisex,
            25_000,
            null,
            [new ProductVariantRequest(1, 2, null)],
            WholesalePriceAr: 20_000);

    private static CreateProductHandler CreateHandler(
        MemoryCatalogStore store,
        Role role,
        MemoryProductImageStorage? images = null)
    {
        var currentUser = new TestCurrentUser(role == Role.Owner ? 7 : 8, role);
        return new CreateProductHandler(
            store,
            new AuthorizationService(currentUser),
            currentUser,
            images ?? new MemoryProductImageStorage(),
            new TestClock());
    }

    private sealed class MemoryCatalogStore : ICatalogStore
    {
        public CatalogSaveOutcome Outcome { get; init; } = CatalogSaveOutcome.Succeeded;

        public CreateProductCommand? SavedCommand { get; private set; }

        public long ActorUserId { get; private set; }

        public DateTime CreatedAtUtc { get; private set; }

        public bool OptionsRead { get; private set; }

        public Task<CatalogOptions> GetOptionsAsync(CancellationToken cancellationToken)
        {
            OptionsRead = true;
            return Task.FromResult(new CatalogOptions([], [], []));
        }

        public Task<CatalogCreationResult> CreateProductAsync(
            CreateProductCommand command,
            long actorUserId,
            DateTime createdAtUtc,
            CancellationToken cancellationToken)
        {
            SavedCommand = command;
            ActorUserId = actorUserId;
            CreatedAtUtc = createdAtUtc;
            return Task.FromResult(new CatalogCreationResult(
                Outcome,
                Outcome == CatalogSaveOutcome.Succeeded
                    ? new CreatedProductSummary(1, "TSH-0001", command.Name, [])
                    : null));
        }

        public Task<PagedCatalogProducts> GetProductsAsync(
            ProductListQuery query,
            CancellationToken cancellationToken) =>
            Task.FromResult(new PagedCatalogProducts([], 0, query.PageIndex, query.PageSize));
    }

    private sealed class MemoryProductImageStorage : IProductImageStorage
    {
        public string? StoredSourcePath { get; private set; }

        public ProductImageFiles? DeletedImage { get; private set; }

        public Result<ProductImageFiles> Store(string sourcePath)
        {
            StoredSourcePath = sourcePath;
            return Result<ProductImageFiles>.Success(new ProductImageFiles(
                "images/products/product.jpg",
                "images/products/product-thumb.jpg"));
        }

        public void Delete(ProductImageFiles image)
        {
            DeletedImage = image;
        }

        public string GetAbsolutePath(string relativePath) => relativePath;
    }

    private sealed class TestCurrentUser(long id, Role role) : ICurrentUser
    {
        public long Id { get; } = id;

        public Role Role { get; } = role;

        public bool MustChangePassword => false;
    }

    private sealed class TestClock : IBusinessClock
    {
        public DateTime UtcNow => AtUtc;

        public DateOnly Today => DateOnly.FromDateTime(AtUtc);

        public DateOnly ToBusinessDate(DateTime utc) => DateOnly.FromDateTime(utc);
    }
}
