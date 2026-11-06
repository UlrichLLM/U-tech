using Microsoft.EntityFrameworkCore;
using Shouldly;
using UTech.Application.Features.Catalog;
using UTech.Application.Features.Identity;
using UTech.Domain.Catalog;
using UTech.Domain.Identity;
using UTech.Infrastructure.Persistence;
using UTech.Infrastructure.Tests.Support;

namespace UTech.Infrastructure.Tests.Catalog;

public sealed class EfCatalogStoreTests
{
    private static readonly DateTime AtUtc = new(2026, 11, 3, 8, 0, 0, DateTimeKind.Utc);

    [Fact]
    public async Task CreateProductAsync_ThreeColorsAndFiveSizes_CreatesUniqueSkuAndEanVariantsAtomically()
    {
        await using var database = new SqliteTestDatabase();
        await database.InitializeAsync();
        var actorId = await CreateOwnerAsync(database);
        await using var context = database.CreateContext();
        var store = new EfCatalogStore(context);
        var command = CreateCommand(
            Enumerable.Range(1, 3)
                .SelectMany(colorId => Enumerable.Range(1, 5)
                    .Select(sizeId => new ProductVariantRequest(
                        colorId,
                        sizeId,
                        colorId == 1 && sizeId == 1 ? 30_000 : null)))
                .ToArray()) with
        { WholesalePriceAr = 20_000 };

        var result = await store.CreateProductAsync(
            command,
            actorId,
            AtUtc,
            TestContext.Current.CancellationToken);

        result.Outcome.ShouldBe(CatalogSaveOutcome.Succeeded);
        result.Product!.Code.ShouldBe("TSH-0001");
        result.Product.Variants.Count.ShouldBe(15);
        result.Product.Variants.Select(variant => variant.Sku).Distinct().Count().ShouldBe(15);
        result.Product.Variants.Select(variant => variant.Barcode).Distinct().Count().ShouldBe(15);
        result.Product.Variants.ShouldContain(variant => variant.Sku == "TSH-0001-NOI-XS");
        result.Product.Variants.ShouldContain(variant => variant.Barcode == "2000000000015");
        result.Product.Variants.ShouldAllBe(variant => InternalBarcode.Parse(variant.Barcode).IsSuccess);

        var products = await context.Products.ToListAsync(TestContext.Current.CancellationToken);
        products.Count.ShouldBe(1);
        products[0].CreatedAtUtc.ShouldBe(AtUtc);
        products[0].IsActive.ShouldBeTrue();
        products[0].SalePrice.Ariary.ShouldBe(25_000);
        products[0].WholesalePrice.Ariary.ShouldBe(20_000);
        products[0].CostPrice!.Value.Ariary.ShouldBe(12_000);

        var variants = await context.ProductVariants
            .OrderBy(variant => variant.Id)
            .ToListAsync(TestContext.Current.CancellationToken);
        variants.Count.ShouldBe(15);
        variants.ShouldAllBe(variant => variant.QuantityOnHand == 0 && variant.ReorderLevel == 2);
        variants.Single(variant => variant.Sku.Value == "TSH-0001-NOI-XS")
            .PriceOverride!.Value.Ariary.ShouldBe(30_000);
        (await context.AuditLogs.CountAsync(
            log => log.Action == "ProductCreated",
            TestContext.Current.CancellationToken)).ShouldBe(1);
    }

    [Fact]
    public async Task CreateProductAsync_WhenImagePathsAreProvided_PersistsRelativeImagePaths()
    {
        await using var database = new SqliteTestDatabase();
        await database.InitializeAsync();
        var actorId = await CreateOwnerAsync(database);
        await using var context = database.CreateContext();
        var images = new ProductImageFiles(
            "images/products/product.jpg",
            "images/products/product-thumb.jpg");

        var result = await new EfCatalogStore(context).CreateProductAsync(
            CreateCommand([new ProductVariantRequest(1, 1, null)]) with { Images = images },
            actorId,
            AtUtc,
            TestContext.Current.CancellationToken);

        result.Outcome.ShouldBe(CatalogSaveOutcome.Succeeded);
        var product = await context.Products.SingleAsync(TestContext.Current.CancellationToken);
        product.ImagePath.ShouldBe(images.ImagePath);
        product.ThumbnailPath.ShouldBe(images.ThumbnailPath);
    }

    [Fact]
    public async Task CreateProductAsync_WhenVariantHasSizeFromAnotherScale_RollsBackProductAndSequences()
    {
        await using var database = new SqliteTestDatabase();
        await database.InitializeAsync();
        var actorId = await CreateOwnerAsync(database);
        await using var context = database.CreateContext();
        var store = new EfCatalogStore(context);
        var shoeSize = await context.Sizes
            .Where(size => size.SizeScaleId == 5)
            .OrderBy(size => size.SortOrder)
            .FirstAsync(TestContext.Current.CancellationToken);

        var invalid = await store.CreateProductAsync(
            CreateCommand([new ProductVariantRequest(1, shoeSize.Id, null)]),
            actorId,
            AtUtc,
            TestContext.Current.CancellationToken);

        invalid.Outcome.ShouldBe(CatalogSaveOutcome.InvalidSize);
        (await context.Products.CountAsync(TestContext.Current.CancellationToken)).ShouldBe(0);
        (await context.ProductVariants.CountAsync(TestContext.Current.CancellationToken)).ShouldBe(0);

        var valid = await store.CreateProductAsync(
            CreateCommand([new ProductVariantRequest(1, 1, null)]),
            actorId,
            AtUtc,
            TestContext.Current.CancellationToken);

        valid.Outcome.ShouldBe(CatalogSaveOutcome.Succeeded);
        valid.Product!.Code.ShouldBe("TSH-0001");
        valid.Product.Variants.Single().Barcode.ShouldBe("2000000000015");
    }

    [Fact]
    public async Task CreateProductAsync_WhenReferenceIsInactive_DoesNotConsumeProductCode()
    {
        await using var database = new SqliteTestDatabase();
        await database.InitializeAsync();
        var actorId = await CreateOwnerAsync(database);
        await using var context = database.CreateContext();
        var inactiveColor = await context.Colors.SingleAsync(
            color => color.Id == 1,
            TestContext.Current.CancellationToken);
        inactiveColor.IsActive = false;
        await context.SaveChangesAsync(TestContext.Current.CancellationToken);
        var store = new EfCatalogStore(context);

        var rejected = await store.CreateProductAsync(
            CreateCommand([new ProductVariantRequest(1, 1, null)]),
            actorId,
            AtUtc,
            TestContext.Current.CancellationToken);

        rejected.Outcome.ShouldBe(CatalogSaveOutcome.InvalidColor);
        (await context.Products.CountAsync(TestContext.Current.CancellationToken)).ShouldBe(0);

        inactiveColor.IsActive = true;
        await context.SaveChangesAsync(TestContext.Current.CancellationToken);
        var saved = await store.CreateProductAsync(
            CreateCommand([new ProductVariantRequest(1, 1, null)]),
            actorId,
            AtUtc,
            TestContext.Current.CancellationToken);

        saved.Outcome.ShouldBe(CatalogSaveOutcome.Succeeded);
        saved.Product!.Code.ShouldBe("TSH-0001");
    }

    [Fact]
    public async Task GetOptionsAsync_ReturnsOnlyActiveReferences()
    {
        await using var database = new SqliteTestDatabase();
        await database.InitializeAsync();
        await using var context = database.CreateContext();
        (await context.Colors.SingleAsync(color => color.Id == 1, TestContext.Current.CancellationToken))
            .IsActive = false;
        (await context.Categories.SingleAsync(
            category => category.Id == 1,
            TestContext.Current.CancellationToken)).IsActive = false;
        (await context.Sizes.SingleAsync(size => size.Id == 1, TestContext.Current.CancellationToken))
            .IsActive = false;
        await context.SaveChangesAsync(TestContext.Current.CancellationToken);

        var options = await new EfCatalogStore(context).GetOptionsAsync(TestContext.Current.CancellationToken);

        options.Categories.ShouldNotContain(category => category.Id == 1);
        options.Colors.ShouldNotContain(color => color.Id == 1);
        options.Sizes.ShouldNotContain(size => size.Id == 1);
    }

    [Fact]
    public async Task GetVariantsAsync_UsesVariantOverrideOrProductSalePrice()
    {
        await using var database = new SqliteTestDatabase();
        await database.InitializeAsync();
        var actorId = await CreateOwnerAsync(database);
        await using var context = database.CreateContext();
        var result = await new EfCatalogStore(context).CreateProductAsync(
            CreateCommand([
                new ProductVariantRequest(1, 1, 30_000),
                new ProductVariantRequest(2, 1, null)
            ]),
            actorId,
            AtUtc,
            TestContext.Current.CancellationToken);

        var variants = await new EfCatalogStore(context).GetVariantsAsync(
            result.Product!.Id,
            TestContext.Current.CancellationToken);

        variants.ShouldContain(variant => variant.Sku.EndsWith("-NOI-XS", StringComparison.Ordinal)
            && variant.UnitPriceAr == 30_000);
        variants.ShouldContain(variant => variant.UnitPriceAr == 25_000);
        variants.ShouldAllBe(variant => variant.WholesaleUnitPriceAr == 20_000);
    }

    [Fact]
    public async Task GetProductsAsync_SearchesNameCodeSkuAndBarcode()
    {
        await using var database = new SqliteTestDatabase();
        await database.InitializeAsync();
        var actorId = await CreateOwnerAsync(database);
        await using var context = database.CreateContext();
        var store = new EfCatalogStore(context);
        await store.CreateProductAsync(
            CreateCommand([new ProductVariantRequest(1, 1, null)]),
            actorId,
            AtUtc,
            TestContext.Current.CancellationToken);

        foreach (var searchText in new[]
        {
            "t-shirt coton",
            "tsh-0001",
            "tsh-0001-noi-xs",
            "2000000000015"
        })
        {
            var result = await store.GetProductsAsync(
                new ProductListQuery(SearchText: searchText),
                TestContext.Current.CancellationToken);

            result.TotalCount.ShouldBe(1);
            result.Items.Single().Code.ShouldBe("TSH-0001");
        }
    }

    [Fact]
    public async Task GetProductsAsync_AppliesVariantFiltersToOneMatchingVariantAndAggregatesStock()
    {
        await using var database = new SqliteTestDatabase();
        await database.InitializeAsync();
        var actorId = await CreateOwnerAsync(database);
        await using var context = database.CreateContext();
        var created = await new EfCatalogStore(context).CreateProductAsync(
            CreateCommand([
                new ProductVariantRequest(1, 1, null),
                new ProductVariantRequest(2, 2, null)
            ]),
            actorId,
            AtUtc,
            TestContext.Current.CancellationToken);
        created.Outcome.ShouldBe(CatalogSaveOutcome.Succeeded);

        var matching = await new EfCatalogStore(context).GetProductsAsync(
            new ProductListQuery(
                CategoryId: 1,
                Gender: ProductGender.Unisex,
                ColorId: 2,
                SizeId: 2,
                LowStockOnly: true),
            TestContext.Current.CancellationToken);
        var crossVariantMismatch = await new EfCatalogStore(context).GetProductsAsync(
            new ProductListQuery(ColorId: 2, SizeId: 1),
            TestContext.Current.CancellationToken);
        var colorFiltered = await new EfCatalogStore(context).GetProductsAsync(
            new ProductListQuery(ColorId: 1),
            TestContext.Current.CancellationToken);

        matching.TotalCount.ShouldBe(1);
        matching.Items.Single().QuantityOnHand.ShouldBe(0);
        crossVariantMismatch.TotalCount.ShouldBe(0);
        colorFiltered.Items.Single().VariantCount.ShouldBe(2);
        colorFiltered.Items.Single().QuantityOnHand.ShouldBe(0);
    }

    [Fact]
    public async Task GetProductsAsync_ExcludesInactiveProductsAndPaginatesInStableNameOrder()
    {
        await using var database = new SqliteTestDatabase();
        await database.InitializeAsync();
        var actorId = await CreateOwnerAsync(database);
        await using var context = database.CreateContext();
        var store = new EfCatalogStore(context);
        await store.CreateProductAsync(
            CreateCommand([new ProductVariantRequest(1, 1, null)]) with { Name = "Zèbre" },
            actorId,
            AtUtc,
            TestContext.Current.CancellationToken);
        await store.CreateProductAsync(
            CreateCommand([new ProductVariantRequest(1, 1, null)]) with { Name = "Aigle" },
            actorId,
            AtUtc,
            TestContext.Current.CancellationToken);
        await store.CreateProductAsync(
            CreateCommand([new ProductVariantRequest(1, 1, null)]) with { Name = "T-shirt" },
            actorId,
            AtUtc,
            TestContext.Current.CancellationToken);
        await context.Products
            .Where(product => product.Name == "Zèbre")
            .ExecuteUpdateAsync(
                setters => setters.SetProperty(product => product.IsActive, false),
                TestContext.Current.CancellationToken);

        var firstPage = await store.GetProductsAsync(
            new ProductListQuery(PageIndex: 0, PageSize: 1),
            TestContext.Current.CancellationToken);
        var secondPage = await store.GetProductsAsync(
            new ProductListQuery(PageIndex: 1, PageSize: 1),
            TestContext.Current.CancellationToken);
        var thirdPage = await store.GetProductsAsync(
            new ProductListQuery(PageIndex: 2, PageSize: 1),
            TestContext.Current.CancellationToken);

        firstPage.TotalCount.ShouldBe(2);
        firstPage.Items.Single().Name.ShouldBe("Aigle");
        secondPage.Items.Single().Name.ShouldBe("T-shirt");
        thirdPage.Items.ShouldBeEmpty();
    }

    [Fact]
    public async Task CreateProductAsync_UsesCategoryScopedProductSequenceAndGlobalBarcodeSequence()
    {
        await using var database = new SqliteTestDatabase();
        await database.InitializeAsync();
        var actorId = await CreateOwnerAsync(database);
        await using var context = database.CreateContext();
        var store = new EfCatalogStore(context);

        var firstInCategory = await store.CreateProductAsync(
            CreateCommand([new ProductVariantRequest(1, 1, null)]),
            actorId,
            AtUtc,
            TestContext.Current.CancellationToken);
        var firstInOtherCategory = await store.CreateProductAsync(
            CreateCommand([new ProductVariantRequest(1, 1, null)]) with { CategoryId = 8 },
            actorId,
            AtUtc,
            TestContext.Current.CancellationToken);
        var secondInCategory = await store.CreateProductAsync(
            CreateCommand([new ProductVariantRequest(2, 1, null)]),
            actorId,
            AtUtc,
            TestContext.Current.CancellationToken);

        firstInCategory.Product!.Code.ShouldBe("TSH-0001");
        firstInOtherCategory.Product!.Code.ShouldBe("SHO-0001");
        secondInCategory.Product!.Code.ShouldBe("TSH-0002");
        firstInCategory.Product.Variants.Single().Barcode.ShouldBe("2000000000015");
        firstInOtherCategory.Product.Variants.Single().Barcode.ShouldBe("2000000000022");
        secondInCategory.Product.Variants.Single().Barcode.ShouldBe("2000000000039");
    }

    [Fact]
    public async Task CreateProductAsync_WhenAuditWriteFails_RollsBackProductVariantsAndCounters()
    {
        await using var database = new SqliteTestDatabase();
        await database.InitializeAsync();

        await using (var failedContext = database.CreateContext())
        {
            var store = new EfCatalogStore(failedContext);
            await Should.ThrowAsync<DbUpdateException>(() => store.CreateProductAsync(
                CreateCommand([new ProductVariantRequest(1, 1, null)]),
                999,
                AtUtc,
                TestContext.Current.CancellationToken));
            (await failedContext.Products.CountAsync(TestContext.Current.CancellationToken)).ShouldBe(0);
            (await failedContext.ProductVariants.CountAsync(TestContext.Current.CancellationToken)).ShouldBe(0);
        }

        await using var verificationContext = database.CreateContext();
        var saved = await new EfCatalogStore(verificationContext).CreateProductAsync(
            CreateCommand([new ProductVariantRequest(1, 1, null)]),
            await CreateOwnerAsync(database),
            AtUtc,
            TestContext.Current.CancellationToken);

        saved.Outcome.ShouldBe(CatalogSaveOutcome.Succeeded);
        saved.Product!.Code.ShouldBe("TSH-0001");
        saved.Product.Variants.Single().Barcode.ShouldBe("2000000000015");
    }

    private static CreateProductCommand CreateCommand(IReadOnlyList<ProductVariantRequest> variants) =>
        new("T-shirt coton", "Col rond", 1, ProductGender.Unisex, 25_000, 12_000, variants)
        {
            WholesalePriceAr = 20_000
        };

    private static async Task<long> CreateOwnerAsync(SqliteTestDatabase database)
    {
        await using var context = database.CreateContext();
        var owner = User.Create(
            "owner",
            "Propriétaire",
            Role.Owner,
            new PasswordHash("hash", "salt", 600_000),
            AtUtc).Value;
        (await new EfIdentityStore(context).CreateInitialOwnerAsync(
            owner,
            new ShopProfile("Boutique U", null, null, null, null),
            TestContext.Current.CancellationToken)).ShouldBeTrue();
        return owner.Id;
    }
}
