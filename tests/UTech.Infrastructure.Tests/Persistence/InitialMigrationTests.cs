using Microsoft.EntityFrameworkCore;
using Shouldly;
using UTech.Application.Features.Printing;
using UTech.Infrastructure.Persistence;
using UTech.Infrastructure.Tests.Support;

namespace UTech.Infrastructure.Tests.Persistence;

public sealed class InitialMigrationTests
{
    [Fact]
    public async Task InitializeAsync_MigratesReferenceDataAndFixedSeeds()
    {
        await using var database = new SqliteTestDatabase();
        await database.InitializeAsync();
        await using var context = database.CreateContext();

        (await context.SizeScales.CountAsync(TestContext.Current.CancellationToken)).ShouldBe(7);
        (await context.Categories.CountAsync(TestContext.Current.CancellationToken)).ShouldBe(13);
        (await context.Sizes.CountAsync(TestContext.Current.CancellationToken)).ShouldBe(55);
        (await context.Sizes.AllAsync(size => size.IsActive, TestContext.Current.CancellationToken)).ShouldBeTrue();
        (await context.PaymentMethods.CountAsync(TestContext.Current.CancellationToken)).ShouldBe(5);
        (await context.ShopSettings.CountAsync(TestContext.Current.CancellationToken)).ShouldBe(1);
    }

    [Fact]
    public async Task InitializeAsync_CreatesDatabaseWithValidIntegrity()
    {
        await using var database = new SqliteTestDatabase();
        await database.InitializeAsync();
        await using var context = database.CreateContext();

        var connection = context.Database.GetDbConnection();
        await connection.OpenAsync(TestContext.Current.CancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = "PRAGMA integrity_check;";
        var result = (string?)await command.ExecuteScalarAsync(TestContext.Current.CancellationToken);

        result.ShouldBe("ok");
    }

    [Fact]
    public async Task InitializeAsync_CreatesIdentityAndShopProfileSchema()
    {
        await using var database = new SqliteTestDatabase();
        await database.InitializeAsync();
        await using var context = database.CreateContext();

        (await TableExistsAsync(context, "Users")).ShouldBeTrue();
        (await TableExistsAsync(context, "AuditLogs")).ShouldBeTrue();
        (await ColumnExistsAsync(context, "ShopSettings", "Nif")).ShouldBeTrue();
        (await ColumnExistsAsync(context, "ShopSettings", "Stat")).ShouldBeTrue();
        (await ColumnExistsAsync(context, "ShopSettings", "Address")).ShouldBeTrue();
    }

    [Fact]
    public async Task InitializeAsync_CreatesProductImagePathColumns()
    {
        await using var database = new SqliteTestDatabase();
        await database.InitializeAsync();
        await using var context = database.CreateContext();

        (await ColumnExistsAsync(context, "Products", "ImagePath")).ShouldBeTrue();
        (await ColumnExistsAsync(context, "Products", "ThumbnailPath")).ShouldBeTrue();
        (await ColumnExistsAsync(context, "Products", "WholesalePriceAr")).ShouldBeTrue();
    }

    [Fact]
    public async Task InitializeAsync_CreatesLogoStorageForShopAndInvoiceSnapshots()
    {
        await using var database = new SqliteTestDatabase();
        await database.InitializeAsync();
        await using var context = database.CreateContext();

        (await ColumnExistsAsync(context, "ShopSettings", "InvoiceLogoBytes")).ShouldBeTrue();
        (await ColumnExistsAsync(context, "Invoices", "ShopLogoBytes")).ShouldBeTrue();
    }

    [Fact]
    public async Task PrinterSettingsStore_RoundTripsSettingsThroughMigratedSqliteDatabase()
    {
        await using var database = new SqliteTestDatabase();
        await database.InitializeAsync();
        var settings = new PrinterSettings("Thermal-80", 48, 19, 858);

        await using (var context = database.CreateContext())
        {
            var store = new EfPrinterSettingsStore(context);
            await store.SaveAsync(settings, TestContext.Current.CancellationToken);
        }

        await using var verifyContext = database.CreateContext();
        var loaded = await new EfPrinterSettingsStore(verifyContext)
            .GetAsync(TestContext.Current.CancellationToken);

        loaded.ShouldBe(settings);
    }

    [Fact]
    public async Task ShopLogoStore_RoundTripsLogoBytesThroughMigratedSqliteDatabase()
    {
        await using var database = new SqliteTestDatabase();
        await database.InitializeAsync();
        var logo = Convert.FromBase64String(
            "iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAIAAACQd1PeAAAADUlEQVR4nGP4z8AAAAMBAQDJ/pLvAAAAAElFTkSuQmCC");

        await using (var context = database.CreateContext())
        {
            await new EfShopLogoStore(context).SaveAsync(logo, TestContext.Current.CancellationToken);
        }

        await using var verifyContext = database.CreateContext();
        var loaded = await new EfShopLogoStore(verifyContext).GetAsync(TestContext.Current.CancellationToken);

        loaded.ShouldBe(logo);
    }

    [Fact]
    public async Task Migrate_FromCashSchema_AddsPrinterSettingsWithoutLosingShopSettings()
    {
        await using var database = new SqliteTestDatabase();
        await using (var context = database.CreateContext())
        {
            await context.Database.MigrateAsync(
                "20261105174312_ConfirmCashRemittance",
                TestContext.Current.CancellationToken);
            await context.Database.MigrateAsync(TestContext.Current.CancellationToken);
        }

        await using var verifyContext = database.CreateContext();
        var settings = await new EfPrinterSettingsStore(verifyContext)
            .GetAsync(TestContext.Current.CancellationToken);

        settings.ShouldBe(new PrinterSettings(null, 42, 19, 858));
        (await verifyContext.ShopSettings.CountAsync(TestContext.Current.CancellationToken)).ShouldBe(1);
    }

    [Fact]
    public async Task Migrate_FromInvoiceSchema_PreservesShopProfileAndAddsLogoSnapshots()
    {
        await using var database = new SqliteTestDatabase();
        await using (var context = database.CreateContext())
        {
            await context.Database.MigrateAsync(
                "20261106135439_AddInvoices",
                TestContext.Current.CancellationToken);
            await context.Database.ExecuteSqlRawAsync(
                "UPDATE ShopSettings SET ShopName = 'Boutique existante' WHERE Id = 1",
                TestContext.Current.CancellationToken);
            await context.Database.MigrateAsync(TestContext.Current.CancellationToken);
        }

        await using var migratedContext = database.CreateContext();
        var settings = await migratedContext.ShopSettings.SingleAsync(TestContext.Current.CancellationToken);
        settings.ShopName.ShouldBe("Boutique existante");
        settings.InvoiceLogoBytes.ShouldBeNull();
        (await ColumnExistsAsync(migratedContext, "Invoices", "ShopLogoBytes")).ShouldBeTrue();
    }

    [Fact]
    public async Task Migrate_FromCatalogSchema_PreservesExistingProductsAndAddsEmptyImagePaths()
    {
        await using var database = new SqliteTestDatabase();
        await using (var context = database.CreateContext())
        {
            await context.Database.MigrateAsync(
                "20261103160419_CreateCatalogProducts",
                TestContext.Current.CancellationToken);
            await context.Database.ExecuteSqlRawAsync(
                """
                INSERT INTO "Products"
                    ("Code", "Name", "CategoryId", "Gender", "SalePriceAr", "CostPriceAr", "IsActive", "CreatedAtUtc")
                VALUES
                    ('TSH-0001', 'T-shirt existant', 1, 'Unisex', 25000, NULL, 1, '2026-11-03 08:00:00');
                """,
                TestContext.Current.CancellationToken);

            await context.Database.MigrateAsync(TestContext.Current.CancellationToken);
        }

        await using var migratedContext = database.CreateContext();
        var product = await migratedContext.Products.SingleAsync(TestContext.Current.CancellationToken);
        product.Name.ShouldBe("T-shirt existant");
        product.ImagePath.ShouldBeNull();
        product.ThumbnailPath.ShouldBeNull();
        product.WholesalePrice.Ariary.ShouldBe(25_000);
    }

    [Fact]
    public void CreateDbContext_WhenCreatedForTooling_ExposesSeededModel()
    {
        var context = new UTechDbContextFactory().CreateDbContext([]);
        using (context)
        {
            context.Model.FindEntityType(typeof(UTech.Infrastructure.Persistence.Entities.Category))
                .ShouldNotBeNull();
        }
    }

    private static async Task<bool> TableExistsAsync(UTechDbContext context, string tableName)
    {
        var connection = context.Database.GetDbConnection();
        await connection.OpenAsync(TestContext.Current.CancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = "SELECT EXISTS(SELECT 1 FROM sqlite_master WHERE type = 'table' AND name = $name);";
        var parameter = command.CreateParameter();
        parameter.ParameterName = "$name";
        parameter.Value = tableName;
        command.Parameters.Add(parameter);
        return await command.ExecuteScalarAsync(TestContext.Current.CancellationToken) is 1L;
    }

    private static async Task<bool> ColumnExistsAsync(
        UTechDbContext context,
        string tableName,
        string columnName)
    {
        var connection = context.Database.GetDbConnection();
        await connection.OpenAsync(TestContext.Current.CancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = $"PRAGMA table_info('{tableName}');";
        await using var reader = await command.ExecuteReaderAsync(TestContext.Current.CancellationToken);
        while (await reader.ReadAsync(TestContext.Current.CancellationToken))
        {
            if (string.Equals(reader.GetString(1), columnName, StringComparison.Ordinal))
            {
                return true;
            }
        }

        return false;
    }
}
