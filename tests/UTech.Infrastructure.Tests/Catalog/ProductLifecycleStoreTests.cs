using Microsoft.EntityFrameworkCore;
using Shouldly;
using UTech.Application.Features.Catalog;
using UTech.Application.Features.Identity;
using UTech.Application.Features.Inventory;
using UTech.Domain.Catalog;
using UTech.Domain.Identity;
using UTech.Domain.Inventory;
using UTech.Infrastructure.Persistence;
using UTech.Infrastructure.Tests.Support;

namespace UTech.Infrastructure.Tests.Catalog;

public sealed class ProductLifecycleStoreTests
{
    private static readonly DateTime AtUtc = new(2026, 11, 3, 8, 0, 0, DateTimeKind.Utc);
    private static readonly DateOnly BusinessDate = new(2026, 11, 3);

    [Fact]
    public async Task BR45_DeactivatingProductAndVariantsPreservesInventoryHistoryAndAudits()
    {
        await using var database = new SqliteTestDatabase();
        await database.InitializeAsync();
        var actorId = await CreateOwnerAsync(database);
        await using var context = database.CreateContext();
        var productId = await CreateProductAsync(context, actorId);
        var variantIds = await context.ProductVariants
            .OrderBy(item => item.Id)
            .Select(item => item.Id)
            .ToArrayAsync(TestContext.Current.CancellationToken);
        var inventoryStore = new EfInventoryStore(context);
        (await inventoryStore.RecordMovementAsync(
            new RecordStockMovementCommand(
                variantIds[0],
                StockMovementType.Receipt,
                4,
                null,
                null),
            actorId,
            AtUtc,
            BusinessDate,
            TestContext.Current.CancellationToken)).ShouldBe(StockMovementSaveOutcome.Succeeded);

        var store = new EfCatalogStore(context);
        var result = await store.DeactivateProductAsync(
            productId,
            actorId,
            AtUtc.AddMinutes(1),
            TestContext.Current.CancellationToken);

        result.ShouldBe(CatalogLifecycleOutcome.Succeeded);
        (await context.Products.SingleAsync(
            item => item.Id == productId,
            TestContext.Current.CancellationToken)).IsActive.ShouldBeFalse();
        (await context.ProductVariants
            .Where(item => item.ProductId == productId)
            .AnyAsync(item => item.IsActive, TestContext.Current.CancellationToken)).ShouldBeFalse();
        (await store.GetProductsAsync(
            new ProductListQuery(),
            TestContext.Current.CancellationToken)).TotalCount.ShouldBe(0);
        (await inventoryStore.GetInventoryAsync(
            new InventoryQuery(),
            TestContext.Current.CancellationToken)).TotalCount.ShouldBe(0);

        var movement = await context.StockMovements.SingleAsync(TestContext.Current.CancellationToken);
        movement.QuantityDelta.ShouldBe(4);
        (await context.ProductVariants
            .Where(item => item.Id == variantIds[0])
            .Select(item => item.QuantityOnHand)
            .SingleAsync(TestContext.Current.CancellationToken)).ShouldBe(4);
        (await context.AuditLogs
            .Where(log => log.Action == "ProductDeactivated"
                || log.Action == "ProductVariantDeactivated")
            .CountAsync(TestContext.Current.CancellationToken)).ShouldBe(3);
    }

    [Fact]
    public async Task BR45_DeactivatingOneVariantLeavesOtherActiveVariantVisible()
    {
        await using var database = new SqliteTestDatabase();
        await database.InitializeAsync();
        var actorId = await CreateOwnerAsync(database);
        await using var context = database.CreateContext();
        var productId = await CreateProductAsync(context, actorId);
        var variantIds = await context.ProductVariants
            .OrderBy(item => item.Id)
            .Select(item => item.Id)
            .ToArrayAsync(TestContext.Current.CancellationToken);
        var store = new EfCatalogStore(context);
        var inventoryStore = new EfInventoryStore(context);
        (await inventoryStore.RecordMovementAsync(
            new RecordStockMovementCommand(
                variantIds[0],
                StockMovementType.Receipt,
                3,
                null,
                null),
            actorId,
            AtUtc,
            BusinessDate,
            TestContext.Current.CancellationToken)).ShouldBe(StockMovementSaveOutcome.Succeeded);

        var result = await store.DeactivateVariantAsync(
            variantIds[0],
            actorId,
            AtUtc,
            TestContext.Current.CancellationToken);

        result.ShouldBe(CatalogLifecycleOutcome.Succeeded);
        var activeVariants = await store.GetVariantsAsync(
            productId,
            TestContext.Current.CancellationToken);
        activeVariants.Select(item => item.Id).ShouldBe([variantIds[1]]);
        var product = (await store.GetProductsAsync(
            new ProductListQuery(),
            TestContext.Current.CancellationToken)).Items.Single();
        product.VariantCount.ShouldBe(1);
        product.QuantityOnHand.ShouldBe(0);
        (await inventoryStore.GetInventoryAsync(
            new InventoryQuery(),
            TestContext.Current.CancellationToken)).TotalCount.ShouldBe(1);
        (await context.StockMovements.CountAsync(TestContext.Current.CancellationToken)).ShouldBe(1);
        (await context.ProductVariants
            .Where(item => item.Id == variantIds[0])
            .Select(item => item.QuantityOnHand)
            .SingleAsync(TestContext.Current.CancellationToken)).ShouldBe(3);
        (await store.DeactivateVariantAsync(
            variantIds[0],
            actorId,
            AtUtc.AddMinutes(1),
            TestContext.Current.CancellationToken)).ShouldBe(CatalogLifecycleOutcome.AlreadyInactive);
    }

    private static async Task<long> CreateProductAsync(UTechDbContext context, long actorId)
    {
        var result = await new EfCatalogStore(context).CreateProductAsync(
            new CreateProductCommand(
                "T-shirt coton",
                null,
                actorId,
                ProductGender.Unisex,
                25_000,
                12_000,
                [
                    new ProductVariantRequest(1, 1, null),
                    new ProductVariantRequest(2, 2, null)
                ]),
            1,
            AtUtc,
            TestContext.Current.CancellationToken);
        result.Outcome.ShouldBe(CatalogSaveOutcome.Succeeded);
        return result.Product!.Id;
    }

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
