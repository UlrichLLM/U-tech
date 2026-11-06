using System.IO;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Shouldly;
using UTech.Infrastructure.Persistence;
using UTech.Infrastructure.Tests.Support;

namespace UTech.Infrastructure.Tests.Persistence;

public sealed class SqliteMigrationCoordinatorTests
{
    private const string PreviousMigration = "20261105085240_AddProductWholesalePrice";
    private const string SalesMigration = "20261105095050_AddSalesAndCashSessions";

    [Fact]
    public async Task MigrateAsync_PendingMigrationCreatesPreMigrationBackup()
    {
        await using var database = new SqliteTestDatabase(PreviousMigration);
        await database.InitializeAsync();
        await using var context = database.CreateContext();
        var coordinator = new SqliteMigrationCoordinator(TimeProvider.System);

        await coordinator.MigrateAsync(context, TestContext.Current.CancellationToken);

        var backupDirectory = Path.Combine(
            Path.GetDirectoryName(database.DatabasePath)!,
            "backups");
        var backups = Directory.GetFiles(backupDirectory, "*.db");
        backups.Length.ShouldBe(1);
        var backupPath = backups.Single();
        var backupOptions = new DbContextOptionsBuilder<UTechDbContext>()
            .UseSqlite($"Data Source={backupPath};Pooling=False")
            .Options;
        await using var backupContext = new UTechDbContext(backupOptions);
        var backupMigrations = await backupContext.Database.GetAppliedMigrationsAsync(
            TestContext.Current.CancellationToken);
        var appliedMigrations = await context.Database.GetAppliedMigrationsAsync(
            TestContext.Current.CancellationToken);

        backupMigrations.ShouldContain(PreviousMigration);
        backupMigrations.ShouldNotContain(SalesMigration);
        appliedMigrations.ShouldContain(SalesMigration);
    }

    [Fact]
    public async Task MigrateAsync_FailedMigrationPreservesOriginalDatabase()
    {
        await using var database = new SqliteTestDatabase(PreviousMigration);
        await database.InitializeAsync();
        await using var context = database.CreateContext();
        await context.Database.ExecuteSqlRawAsync(
            "CREATE TABLE CashSessions (Id INTEGER PRIMARY KEY);",
            TestContext.Current.CancellationToken);
        var coordinator = new SqliteMigrationCoordinator(TimeProvider.System);

        await Should.ThrowAsync<SqliteException>(
            async () => await coordinator.MigrateAsync(
                context,
                TestContext.Current.CancellationToken));

        await using var connection = new SqliteConnection(
            $"Data Source={database.DatabasePath};Pooling=False");
        await connection.OpenAsync(TestContext.Current.CancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText =
            "SELECT COUNT(*) FROM sqlite_master WHERE type = 'table' AND name = 'CashSessions';";
        var tableCount = (long)(await command.ExecuteScalarAsync(
            TestContext.Current.CancellationToken))!;

        tableCount.ShouldBe(1);
    }

    [Fact]
    public async Task RestoreAsync_ReplacesDatabaseWithBackupSnapshot()
    {
        await using var database = new SqliteTestDatabase(PreviousMigration);
        await database.InitializeAsync();
        await using var context = database.CreateContext();
        var coordinator = new SqliteMigrationCoordinator(TimeProvider.System);

        await coordinator.MigrateAsync(context, TestContext.Current.CancellationToken);

        var backupDirectory = Path.Combine(
            Path.GetDirectoryName(database.DatabasePath)!,
            "backups");
        var backupPath = Directory.GetFiles(backupDirectory, "*.db").Single();
        await context.Database.ExecuteSqlRawAsync(
            "CREATE TABLE TemporaryData (Id INTEGER PRIMARY KEY);",
            TestContext.Current.CancellationToken);
        await SqliteMigrationCoordinator.RestoreAsync(
            context,
            backupPath,
            TestContext.Current.CancellationToken);

        var appliedMigrations = await context.Database.GetAppliedMigrationsAsync(
            TestContext.Current.CancellationToken);
        appliedMigrations.ShouldContain(PreviousMigration);
        appliedMigrations.ShouldNotContain(SalesMigration);
    }

    [Fact]
    public async Task MigrateAsync_NoPendingMigrationDoesNotCreateBackup()
    {
        await using var database = new SqliteTestDatabase();
        await database.InitializeAsync();
        await using var context = database.CreateContext();
        var coordinator = new SqliteMigrationCoordinator(TimeProvider.System);

        await coordinator.MigrateAsync(context, TestContext.Current.CancellationToken);

        Directory.Exists(Path.Combine(
            Path.GetDirectoryName(database.DatabasePath)!,
            "backups")).ShouldBeFalse();
    }

    [Fact]
    public async Task MigrateAsync_NewDatabaseAppliesMigrationsWithoutBackup()
    {
        await using var database = new SqliteTestDatabase();
        await using var context = database.CreateContext();
        var coordinator = new SqliteMigrationCoordinator(TimeProvider.System);

        await coordinator.MigrateAsync(context, TestContext.Current.CancellationToken);

        (await context.Database.GetAppliedMigrationsAsync(
            TestContext.Current.CancellationToken)).ShouldNotBeEmpty();
        Directory.Exists(Path.Combine(
            Path.GetDirectoryName(database.DatabasePath)!,
            "backups")).ShouldBeFalse();
    }
}
