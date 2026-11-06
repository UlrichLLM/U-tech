using Microsoft.EntityFrameworkCore;
using Shouldly;
using UTech.Application.Features.Catalog;
using UTech.Application.Features.Identity;
using UTech.Application.Features.ReferenceData;
using UTech.Domain.Identity;
using UTech.Infrastructure.Persistence;
using UTech.Infrastructure.Tests.Support;

namespace UTech.Infrastructure.Tests.ReferenceData;

public sealed class EfReferenceDataStoreTests
{
    private static readonly DateTime AtUtc = new(2026, 11, 3, 8, 0, 0, DateTimeKind.Utc);

    [Fact]
    public async Task SaveAsync_PersistsAllReferenceTypesAndAuditsChanges()
    {
        await using var database = new SqliteTestDatabase();
        await database.InitializeAsync();
        var actorId = await CreateOwnerAsync(database);
        await using var context = database.CreateContext();
        var store = new EfReferenceDataStore(context);
        (await store.SaveCategoryAsync(
            new CategoryReference(0, "HAT", "Chapeaux", 7, 14, true),
            actorId,
            AtUtc,
            TestContext.Current.CancellationToken)).ShouldBe(ReferenceDataSaveOutcome.Succeeded);
        (await store.SaveSizeAsync(
            new SizeReference(0, 1, "4XL", "4XL", 7, true),
            actorId,
            AtUtc,
            TestContext.Current.CancellationToken)).ShouldBe(ReferenceDataSaveOutcome.Succeeded);
        (await store.SaveColorAsync(
            new ColorReference(0, "PUR", "Pourpre", "#800080", true),
            actorId,
            AtUtc,
            TestContext.Current.CancellationToken)).ShouldBe(ReferenceDataSaveOutcome.Succeeded);
        (await store.SavePaymentMethodAsync(
            new PaymentMethodReference(0, "BANK", "Virement", false, true, true, 6),
            actorId,
            AtUtc,
            TestContext.Current.CancellationToken)).ShouldBe(ReferenceDataSaveOutcome.Succeeded);

        var snapshot = await store.ListAsync(TestContext.Current.CancellationToken);
        snapshot.Categories.ShouldContain(category => category.Code == "HAT");
        snapshot.Sizes.ShouldContain(size => size.Code == "4XL" && size.SortOrder == 7 && size.IsActive);
        snapshot.Colors.ShouldContain(color => color.Code == "PUR" && color.Hex == "#800080");
        snapshot.PaymentMethods.ShouldContain(method => method.Code == "BANK" && method.RequiresReference);

        var auditLogs = await context.AuditLogs
            .Where(log => log.Action == "ReferenceDataChanged")
            .OrderBy(log => log.Id)
            .ToListAsync(TestContext.Current.CancellationToken);
        auditLogs.Count.ShouldBe(4);
        auditLogs.ShouldAllBe(log =>
            log.Action == "ReferenceDataChanged"
            && log.UserId == actorId
            && log.AtUtc == AtUtc
            && log.DetailsJson == null);
    }

    [Fact]
    public async Task SaveCategory_WhenCodeAlreadyExists_ReturnsDuplicateWithoutAudit()
    {
        await using var database = new SqliteTestDatabase();
        await database.InitializeAsync();
        var actorId = await CreateOwnerAsync(database);
        await using var context = database.CreateContext();
        var store = new EfReferenceDataStore(context);

        (await store.SaveCategoryAsync(
            new CategoryReference(0, "TSH", "Autre nom", 1, 20, true),
            actorId,
            AtUtc,
            TestContext.Current.CancellationToken)).ShouldBe(ReferenceDataSaveOutcome.DuplicateCode);

        (await context.AuditLogs.CountAsync(TestContext.Current.CancellationToken)).ShouldBe(1);
        (await context.Categories.CountAsync(TestContext.Current.CancellationToken)).ShouldBe(13);
    }

    [Fact]
    public async Task SaveSize_CanChangeOrderAndDeactivateWithoutDeleting()
    {
        await using var database = new SqliteTestDatabase();
        await database.InitializeAsync();
        var actorId = await CreateOwnerAsync(database);
        await using var context = database.CreateContext();
        var store = new EfReferenceDataStore(context);
        var size = await context.Sizes.SingleAsync(
            item => item.SizeScaleId == 1 && item.Code == "XS",
            TestContext.Current.CancellationToken);

        (await store.SaveSizeAsync(
            new SizeReference(size.Id, size.SizeScaleId, size.Code, size.Label, 9, false),
            actorId,
            AtUtc,
            TestContext.Current.CancellationToken)).ShouldBe(ReferenceDataSaveOutcome.Succeeded);

        var saved = await context.Sizes.SingleAsync(
            item => item.Id == size.Id,
            TestContext.Current.CancellationToken);
        saved.SortOrder.ShouldBe(9);
        saved.IsActive.ShouldBeFalse();
    }

    [Fact]
    public async Task SavePaymentMethod_CannotRemoveLastActiveCashMethod()
    {
        await using var database = new SqliteTestDatabase();
        await database.InitializeAsync();
        var actorId = await CreateOwnerAsync(database);
        await using var context = database.CreateContext();
        var store = new EfReferenceDataStore(context);

        (await store.SavePaymentMethodAsync(
            new PaymentMethodReference(1, "CASH", "Espèces", false, false, true, 1),
            actorId,
            AtUtc,
            TestContext.Current.CancellationToken)).ShouldBe(ReferenceDataSaveOutcome.LastActiveCashMethod);

        var cashMethod = await context.PaymentMethods.SingleAsync(
            method => method.Id == 1,
            TestContext.Current.CancellationToken);
        cashMethod.IsCash.ShouldBeTrue();
        (await context.AuditLogs.CountAsync(TestContext.Current.CancellationToken)).ShouldBe(1);
    }

    [Fact]
    public async Task SaveCategory_WhenProductsExist_CannotChangeSizeScale()
    {
        await using var database = new SqliteTestDatabase();
        await database.InitializeAsync();
        var actorId = await CreateOwnerAsync(database);
        await using var context = database.CreateContext();
        var catalogStore = new EfCatalogStore(context);
        var createdProduct = await catalogStore.CreateProductAsync(
            new CreateProductCommand(
                "T-shirt coton",
                null,
                1,
                UTech.Domain.Catalog.ProductGender.Unisex,
                25_000,
                null,
                [new ProductVariantRequest(1, 1, null)]),
            actorId,
            AtUtc,
            TestContext.Current.CancellationToken);
        createdProduct.Outcome.ShouldBe(CatalogSaveOutcome.Succeeded);

        var referenceStore = new EfReferenceDataStore(context);
        (await referenceStore.SaveCategoryAsync(
            new CategoryReference(1, "TSH", "T-shirts", 2, 1, true),
            actorId,
            AtUtc,
            TestContext.Current.CancellationToken)).ShouldBe(ReferenceDataSaveOutcome.CategoryHasProducts);

        (await context.Categories.SingleAsync(
            category => category.Id == 1,
            TestContext.Current.CancellationToken)).SizeScaleId.ShouldBe(1);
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
