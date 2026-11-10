using System.Globalization;
using System.IO;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Shouldly;
using UTech.Infrastructure.Persistence;
using UTech.Infrastructure.Tests.Support;

namespace UTech.Infrastructure.Tests.Persistence;

public sealed class SqliteApplicationResetServiceTests
{
    [Fact]
    public async Task ResetAsync_CreatesVerifiedBackupRestoresFactoryDataAndDeletesProductImages()
    {
        await using var database = new SqliteTestDatabase();
        await database.InitializeAsync();
        await database.InsertLegacyUserAsync(
            "owner",
            "Propriétaire",
            new DateTime(2026, 11, 3, 8, 0, 0, DateTimeKind.Utc),
            TestContext.Current.CancellationToken);
        await using (var existingContext = database.CreateContext())
        {
            await existingContext.Database.ExecuteSqlRawAsync(
                "CREATE TABLE ResetProbe (Id INTEGER PRIMARY KEY);",
                TestContext.Current.CancellationToken);
        }

        var imageDirectory = Path.Combine(
            Path.GetDirectoryName(database.DatabasePath)!,
            "images",
            "products");
        Directory.CreateDirectory(imageDirectory);
        var imagePath = Path.Combine(imageDirectory, "product.jpg");
        await File.WriteAllBytesAsync(imagePath, [1, 2, 3], TestContext.Current.CancellationToken);

        await using var context = database.CreateContext();
        var service = new SqliteApplicationResetService(
            context,
            Path.GetDirectoryName(database.DatabasePath)!,
            new FixedTimeProvider(new DateTimeOffset(2026, 11, 10, 12, 0, 0, TimeSpan.Zero)));

        var result = await service.ResetAsync(TestContext.Current.CancellationToken);

        result.IsSuccess.ShouldBeTrue();
        Path.GetDirectoryName(result.Value.BackupPath)!.EndsWith("Backups", StringComparison.Ordinal).ShouldBeTrue();
        Path.GetExtension(result.Value.BackupPath).ShouldBe(".bak");
        File.Exists(result.Value.BackupPath).ShouldBeTrue();
        await using (var backup = new SqliteConnection(
            $"Data Source={result.Value.BackupPath};Mode=ReadOnly;Pooling=False"))
        {
            await backup.OpenAsync(TestContext.Current.CancellationToken);
            await using var command = backup.CreateCommand();
            command.CommandText = "SELECT COUNT(*) FROM Users;";
            Convert.ToInt32(
                await command.ExecuteScalarAsync(TestContext.Current.CancellationToken),
                CultureInfo.InvariantCulture)
                .ShouldBe(1);
            command.CommandText =
                "SELECT COUNT(*) FROM sqlite_master WHERE type = 'table' AND name = 'ResetProbe';";
            Convert.ToInt32(
                await command.ExecuteScalarAsync(TestContext.Current.CancellationToken),
                CultureInfo.InvariantCulture)
                .ShouldBe(1);
        }

        (await context.Users.CountAsync(TestContext.Current.CancellationToken)).ShouldBe(0);
        (await context.Categories.CountAsync(TestContext.Current.CancellationToken)).ShouldBeGreaterThan(0);
        (await context.Database.SqlQueryRaw<int>(
            "SELECT COUNT(*) AS Value FROM sqlite_master WHERE type = 'table' AND name = 'ResetProbe'")
            .SingleAsync(TestContext.Current.CancellationToken)).ShouldBe(0);
        File.Exists(imagePath).ShouldBeFalse();
    }

    [Fact]
    public async Task ResetAsync_WhenBackupCannotBeCreated_PreservesDatabaseAndImages()
    {
        await using var database = new SqliteTestDatabase();
        await database.InitializeAsync();
        await database.InsertLegacyUserAsync(
            "owner",
            "Propriétaire",
            new DateTime(2026, 11, 3, 8, 0, 0, DateTimeKind.Utc),
            TestContext.Current.CancellationToken);
        await using var context = database.CreateContext();
        var backupPath = Path.Combine(Path.GetDirectoryName(database.DatabasePath)!, "Backups");
        File.WriteAllText(backupPath, "not a directory");
        var imageDirectory = Path.Combine(
            Path.GetDirectoryName(database.DatabasePath)!,
            "images",
            "products");
        Directory.CreateDirectory(imageDirectory);
        var imagePath = Path.Combine(imageDirectory, "product.jpg");
        await File.WriteAllBytesAsync(imagePath, [1], TestContext.Current.CancellationToken);
        var service = new SqliteApplicationResetService(
            context,
            Path.GetDirectoryName(database.DatabasePath)!,
            new FixedTimeProvider(new DateTimeOffset(2026, 11, 10, 12, 0, 0, TimeSpan.Zero)));

        var result = await service.ResetAsync(TestContext.Current.CancellationToken);

        result.IsSuccess.ShouldBeFalse();
        result.Error.Code.ShouldBe("Reset.BackupFailed");
        (await context.Users.CountAsync(TestContext.Current.CancellationToken)).ShouldBe(1);
        File.Exists(imagePath).ShouldBeTrue();
    }

    [Fact]
    public async Task ResetAsync_WhenFactoryMigrationFails_RestoresOriginalDatabase()
    {
        await using var database = new SqliteTestDatabase();
        await database.InitializeAsync();
        await database.InsertLegacyUserAsync(
            "owner",
            "Propriétaire",
            new DateTime(2026, 11, 3, 8, 0, 0, DateTimeKind.Utc),
            TestContext.Current.CancellationToken);
        var options = new DbContextOptionsBuilder<UTechDbContext>()
            .UseSqlite($"Data Source={database.DatabasePath};Pooling=False")
            .AddInterceptors(new FailMigrationInterceptor())
            .Options;
        await using var context = new UTechDbContext(options);
        var service = new SqliteApplicationResetService(
            context,
            Path.GetDirectoryName(database.DatabasePath)!,
            new FixedTimeProvider(new DateTimeOffset(2026, 11, 10, 12, 0, 0, TimeSpan.Zero)));

        var result = await service.ResetAsync(TestContext.Current.CancellationToken);

        result.IsSuccess.ShouldBeFalse();
        result.Error.Code.ShouldBe("Reset.RecreationFailed");
        Directory.GetFiles(
            Path.Combine(Path.GetDirectoryName(database.DatabasePath)!, "Backups"),
            "*.bak").ShouldHaveSingleItem();
        await using var restoredContext = database.CreateContext();
        (await restoredContext.Users.CountAsync(TestContext.Current.CancellationToken)).ShouldBe(1);
    }

    private sealed class FixedTimeProvider(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }

    private sealed class FailMigrationInterceptor : DbConnectionInterceptor
    {
        private int _connectionOpenCount;

        public override InterceptionResult ConnectionOpening(
            System.Data.Common.DbConnection connection,
            ConnectionEventData eventData,
            InterceptionResult result)
        {
            if (Interlocked.Increment(ref _connectionOpenCount) == 2)
            {
                throw new SqliteException("Injected migration failure.", 1);
            }

            return base.ConnectionOpening(connection, eventData, result);
        }

        public override ValueTask<InterceptionResult> ConnectionOpeningAsync(
            System.Data.Common.DbConnection connection,
            ConnectionEventData eventData,
            InterceptionResult result,
            CancellationToken cancellationToken = default)
        {
            if (Interlocked.Increment(ref _connectionOpenCount) == 2)
            {
                throw new SqliteException("Injected migration failure.", 1);
            }

            return base.ConnectionOpeningAsync(connection, eventData, result, cancellationToken);
        }
    }
}
