using Microsoft.Data.Sqlite;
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

namespace UTech.Infrastructure.Tests.Inventory;

public sealed class EfInventoryStoreTests
{
    private static readonly DateTime AtUtc = new(2026, 11, 3, 8, 0, 0, DateTimeKind.Utc);
    private static readonly DateOnly BusinessDate = new(2026, 11, 3);

    [Fact]
    public async Task RecordMovementAsync_ReceiptAndAdjustment_UpdateBalanceAndAppendHistoryAtomically()
    {
        await using var database = new SqliteTestDatabase();
        await database.InitializeAsync();
        var actorId = await CreateOwnerAsync(database);
        await using var context = database.CreateContext();
        var variantId = await CreateVariantAsync(context, actorId);
        var store = new EfInventoryStore(context);

        var receipt = await store.RecordMovementAsync(
            new RecordStockMovementCommand(
                variantId,
                StockMovementType.Receipt,
                5,
                12_000,
                "Réception fournisseur"),
            actorId,
            AtUtc,
            BusinessDate,
            TestContext.Current.CancellationToken);
        var adjustment = await store.RecordMovementAsync(
            new RecordStockMovementCommand(
                variantId,
                StockMovementType.Adjustment,
                -2,
                null,
                "Correction inventaire"),
            actorId,
            AtUtc.AddMinutes(1),
            BusinessDate,
            TestContext.Current.CancellationToken);

        receipt.ShouldBe(StockMovementSaveOutcome.Succeeded);
        adjustment.ShouldBe(StockMovementSaveOutcome.Succeeded);
        var variant = await context.ProductVariants.SingleAsync(
            item => item.Id == variantId,
            TestContext.Current.CancellationToken);
        variant.QuantityOnHand.ShouldBe(3);
        (await context.StockMovements.SumAsync(
            movement => movement.QuantityDelta,
            TestContext.Current.CancellationToken)).ShouldBe(variant.QuantityOnHand);
        var history = await store.GetMovementHistoryAsync(
            new StockMovementQuery(variantId),
            TestContext.Current.CancellationToken);
        history.TotalCount.ShouldBe(2);
        history.Items[0].Type.ShouldBe(StockMovementType.Adjustment);
        history.Items[1].UnitCostAr.ShouldBe(12_000);
        history.Items[1].BusinessDate.ShouldBe(BusinessDate);
        (await context.AuditLogs.CountAsync(
            log => log.EntityType == "ProductVariant",
            TestContext.Current.CancellationToken)).ShouldBe(2);
    }

    [Fact]
    public async Task RecordMovementAsync_WhenAdjustmentWouldMakeStockNegative_PersistsNothing()
    {
        await using var database = new SqliteTestDatabase();
        await database.InitializeAsync();
        var actorId = await CreateOwnerAsync(database);
        await using var context = database.CreateContext();
        var variantId = await CreateVariantAsync(context, actorId);

        var result = await new EfInventoryStore(context).RecordMovementAsync(
            new RecordStockMovementCommand(
                variantId,
                StockMovementType.Adjustment,
                -1,
                null,
                "Correction inventaire"),
            actorId,
            AtUtc,
            BusinessDate,
            TestContext.Current.CancellationToken);

        result.ShouldBe(StockMovementSaveOutcome.InsufficientStock);
        (await context.ProductVariants
            .Where(item => item.Id == variantId)
            .Select(item => item.QuantityOnHand)
            .SingleAsync(TestContext.Current.CancellationToken)).ShouldBe(0);
        (await context.StockMovements.CountAsync(TestContext.Current.CancellationToken)).ShouldBe(0);
        (await context.AuditLogs.CountAsync(
            log => log.EntityType == "ProductVariant",
            TestContext.Current.CancellationToken)).ShouldBe(0);
    }

    [Fact]
    public async Task RecordMovementAsync_WhenNegativeStockIsConfigured_AllowsAndFlagsNegativeQuantity()
    {
        await using var database = new SqliteTestDatabase();
        await database.InitializeAsync();
        var actorId = await CreateOwnerAsync(database);
        await using var context = database.CreateContext();
        var variantId = await CreateVariantAsync(context, actorId);
        (await context.ShopSettings.SingleAsync(TestContext.Current.CancellationToken))
            .AllowNegativeStock = true;
        await context.SaveChangesAsync(TestContext.Current.CancellationToken);

        var result = await new EfInventoryStore(context).RecordMovementAsync(
            new RecordStockMovementCommand(
                variantId,
                StockMovementType.Adjustment,
                -1,
                null,
                "Perte constatée"),
            actorId,
            AtUtc,
            BusinessDate,
            TestContext.Current.CancellationToken);

        result.ShouldBe(StockMovementSaveOutcome.Succeeded);
        var inventory = await new EfInventoryStore(context).GetInventoryAsync(
            new InventoryQuery(),
            TestContext.Current.CancellationToken);
        inventory.Items.Single(item => item.VariantId == variantId).QuantityOnHand.ShouldBe(-1);
        inventory.Items.Single(item => item.VariantId == variantId).IsLowStock.ShouldBeTrue();
        (await context.StockMovements.SumAsync(
            movement => movement.QuantityDelta,
            TestContext.Current.CancellationToken)).ShouldBe(-1);
    }

    [Fact]
    public async Task GetInventoryAsync_LowStockFilter_ReturnsOnlyLowStockActiveVariants()
    {
        await using var database = new SqliteTestDatabase();
        await database.InitializeAsync();
        var actorId = await CreateOwnerAsync(database);
        await using var context = database.CreateContext();
        var variantId = await CreateVariantAsync(context, actorId);
        var secondVariant = await context.ProductVariants
            .OrderBy(item => item.Id)
            .Skip(1)
            .FirstAsync(TestContext.Current.CancellationToken);
        (await new EfInventoryStore(context).RecordMovementAsync(
            new RecordStockMovementCommand(
                variantId,
                StockMovementType.Receipt,
                5,
                null,
                null),
            actorId,
            AtUtc,
            BusinessDate,
            TestContext.Current.CancellationToken)).ShouldBe(StockMovementSaveOutcome.Succeeded);

        var lowStock = await new EfInventoryStore(context).GetInventoryAsync(
            new InventoryQuery(LowStockOnly: true),
            TestContext.Current.CancellationToken);

        lowStock.TotalCount.ShouldBe(1);
        lowStock.Items.Single().VariantId.ShouldBe(secondVariant.Id);
        lowStock.Items.Single().IsLowStock.ShouldBeTrue();
    }

    [Fact]
    public async Task GetValuationAsync_SumsQuantityAtProductCostAndCountsMissingCosts()
    {
        await using var database = new SqliteTestDatabase();
        await database.InitializeAsync();
        var actorId = await CreateOwnerAsync(database);
        await using var context = database.CreateContext();
        var variantId = await CreateVariantAsync(context, actorId);
        var productId = await context.Products
            .Select(product => product.Id)
            .SingleAsync(TestContext.Current.CancellationToken);
        await context.Database.ExecuteSqlAsync(
            $"UPDATE Products SET CostPriceAr = 10000 WHERE Id = {productId}",
            TestContext.Current.CancellationToken);
        (await new EfInventoryStore(context).RecordMovementAsync(
            new RecordStockMovementCommand(
                variantId,
                StockMovementType.Receipt,
                5,
                12_000,
                null),
            actorId,
            AtUtc,
            BusinessDate,
            TestContext.Current.CancellationToken)).ShouldBe(StockMovementSaveOutcome.Succeeded);

        await using var verification = database.CreateContext();
        var valuation = await new EfInventoryStore(verification)
            .GetValuationAsync(TestContext.Current.CancellationToken);

        valuation.TotalQuantity.ShouldBe(5);
        valuation.TotalCostAr.ShouldBe(50_000);
        valuation.CostedVariants.ShouldBe(2);
        valuation.UncostedVariants.ShouldBe(0);
    }

    [Fact]
    public async Task GetValuationAsync_WithoutProductCost_ReportsUncostedVariants()
    {
        await using var database = new SqliteTestDatabase();
        await database.InitializeAsync();
        var actorId = await CreateOwnerAsync(database);
        await using var context = database.CreateContext();
        var variantId = await CreateVariantAsync(context, actorId);
        var productId = await context.Products
            .Select(product => product.Id)
            .SingleAsync(TestContext.Current.CancellationToken);
        await context.Database.ExecuteSqlAsync(
            $"UPDATE Products SET CostPriceAr = NULL WHERE Id = {productId}",
            TestContext.Current.CancellationToken);
        (await new EfInventoryStore(context).RecordMovementAsync(
            new RecordStockMovementCommand(
                variantId,
                StockMovementType.Receipt,
                2,
                null,
                null),
            actorId,
            AtUtc,
            BusinessDate,
            TestContext.Current.CancellationToken)).ShouldBe(StockMovementSaveOutcome.Succeeded);

        await using var verification = database.CreateContext();
        var valuation = await new EfInventoryStore(verification)
            .GetValuationAsync(TestContext.Current.CancellationToken);

        valuation.TotalQuantity.ShouldBe(2);
        valuation.TotalCostAr.ShouldBe(0);
        valuation.CostedVariants.ShouldBe(0);
        valuation.UncostedVariants.ShouldBe(2);
    }

    [Fact]
    public async Task StockMovements_AreAppendOnlyAtDatabaseLevel()
    {
        await using var database = new SqliteTestDatabase();
        await database.InitializeAsync();
        var actorId = await CreateOwnerAsync(database);
        await using var context = database.CreateContext();
        var variantId = await CreateVariantAsync(context, actorId);
        await new EfInventoryStore(context).RecordMovementAsync(
            new RecordStockMovementCommand(
                variantId,
                StockMovementType.Receipt,
                2,
                null,
                null),
            actorId,
            AtUtc,
            BusinessDate,
            TestContext.Current.CancellationToken);

        await Should.ThrowAsync<SqliteException>(async () =>
        {
            await context.Database.ExecuteSqlInterpolatedAsync(
                $"UPDATE \"StockMovements\" SET \"QuantityDelta\" = 3 WHERE \"VariantId\" = {variantId}",
                TestContext.Current.CancellationToken);
        });
    }

    private static async Task<long> CreateVariantAsync(UTechDbContext context, long actorId)
    {
        var product = await new EfCatalogStore(context).CreateProductAsync(
            new CreateProductCommand(
                "T-shirt coton",
                null,
                1,
                ProductGender.Unisex,
                25_000,
                12_000,
                [
                    new ProductVariantRequest(1, 1, null),
                    new ProductVariantRequest(2, 2, null)
                ]),
            actorId,
            AtUtc,
            TestContext.Current.CancellationToken);
        product.Outcome.ShouldBe(CatalogSaveOutcome.Succeeded);
        return await context.ProductVariants
            .OrderBy(variant => variant.Id)
            .Select(variant => variant.Id)
            .FirstAsync(TestContext.Current.CancellationToken);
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
