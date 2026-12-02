using System.IO;
using Microsoft.EntityFrameworkCore;
using Shouldly;
using UTech.Application.Abstractions;
using UTech.Infrastructure.Persistence;
using UTech.Infrastructure.Tests.Support;

namespace UTech.Infrastructure.Tests.Persistence;

public sealed class SqliteBackupServiceTests
{
    [Fact]
    public async Task CreateAsync_CopiesLiveDatabaseToLocalAndRemovableStorage()
    {
        await using var database = new SqliteTestDatabase();
        await database.InitializeAsync();
        var removablePath = Path.Combine(
            Path.GetTempPath(),
            $"utech-test-usb-{Guid.NewGuid():N}");
        Directory.CreateDirectory(removablePath);
        try
        {
            await using var context = database.CreateContext();
            var now = new DateTimeOffset(2026, 11, 10, 12, 0, 0, TimeSpan.Zero);
            var service = new SqliteBackupService(
                context,
                new FixedTimeProvider(now),
                new TestRemovableDriveCatalog(removablePath));

            var result = await service.CreateAsync(
                BackupReason.Manual,
                TestContext.Current.CancellationToken);

            result.IsSuccess.ShouldBeTrue();
            File.Exists(result.Value.LocalPath).ShouldBeTrue();
            result.Value.RemovableDrivesDetected.ShouldBe(1);
            result.Value.RemovableCopiesCreated.ShouldBe(1);
            result.Value.RemovableCopyFailures.ShouldBe(0);
            var copiedBackup = Directory.GetFiles(
                Path.Combine(removablePath, "U-tech", "backups"),
                "*.db").Single();
            File.Exists(copiedBackup).ShouldBeTrue();
            var backupOptions = new DbContextOptionsBuilder<UTechDbContext>()
                .UseSqlite($"Data Source={result.Value.LocalPath};Pooling=False")
                .Options;
            await using var backupContext = new UTechDbContext(backupOptions);
            (await backupContext.Database.GetAppliedMigrationsAsync(
                TestContext.Current.CancellationToken)).ShouldNotBeEmpty();
        }
        finally
        {
            Directory.Delete(removablePath, recursive: true);
        }
    }

    [Fact]
    public async Task RestoreAsync_VerifiesIntegrityRestoresDataAndKeepsSafetyBackup()
    {
        await using var database = new SqliteTestDatabase();
        await database.InitializeAsync();
        await using (var context = database.CreateContext())
        {
            context.ShopSettings.Single().ShopName = "Avant";
            await context.SaveChangesAsync(TestContext.Current.CancellationToken);
        }

        string backupPath;
        await using (var context = database.CreateContext())
        {
            var service = new SqliteBackupService(
                context,
                new FixedTimeProvider(new DateTimeOffset(2026, 11, 10, 12, 0, 0, TimeSpan.Zero)),
                new TestRemovableDriveCatalog());
            var created = await service.CreateAsync(
                BackupReason.Manual,
                TestContext.Current.CancellationToken);
            created.IsSuccess.ShouldBeTrue();
            backupPath = created.Value.LocalPath;
        }

        await using (var context = database.CreateContext())
        {
            context.ShopSettings.Single().ShopName = "Après";
            await context.SaveChangesAsync(TestContext.Current.CancellationToken);
            var service = new SqliteBackupService(
                context,
                new FixedTimeProvider(new DateTimeOffset(2026, 11, 10, 13, 0, 0, TimeSpan.Zero)),
                new TestRemovableDriveCatalog());

            var restored = await service.RestoreAsync(
                backupPath,
                TestContext.Current.CancellationToken);

            restored.IsSuccess.ShouldBeTrue();
            File.Exists(restored.Value.SafetyBackupPath).ShouldBeTrue();
            restored.Value.RestoredPath.ShouldBe(Path.GetFullPath(backupPath));
        }

        await using var verification = database.CreateContext();
        verification.ShopSettings.Single().ShopName.ShouldBe("Avant");
    }

    [Fact]
    public async Task RestoreAsync_WhenBackupIsMissing_ReturnsFailure()
    {
        await using var database = new SqliteTestDatabase();
        await database.InitializeAsync();
        await using var context = database.CreateContext();
        var service = new SqliteBackupService(
            context,
            TimeProvider.System,
            new TestRemovableDriveCatalog());

        var result = await service.RestoreAsync(
            Path.Combine(Path.GetDirectoryName(database.DatabasePath)!, "missing.db"),
            TestContext.Current.CancellationToken);

        result.IsSuccess.ShouldBeFalse();
        result.Error.Code.ShouldBe("Backup.FileNotFound");
    }

    [Fact]
    public async Task RestoreAsync_WhenBackupIsCorrupt_ReturnsFailureWithoutReplacingDatabase()
    {
        await using var database = new SqliteTestDatabase();
        await database.InitializeAsync();
        var corruptPath = Path.Combine(Path.GetDirectoryName(database.DatabasePath)!, "corrupt.db");
        await File.WriteAllTextAsync(
            corruptPath,
            "not a sqlite database",
            TestContext.Current.CancellationToken);
        await using var context = database.CreateContext();
        var service = new SqliteBackupService(
            context,
            TimeProvider.System,
            new TestRemovableDriveCatalog());

        var result = await service.RestoreAsync(
            corruptPath,
            TestContext.Current.CancellationToken);

        result.IsSuccess.ShouldBeFalse();
        result.Error.Code.ShouldBe("Backup.Corrupt");
    }

    [Fact]
    public async Task CreateDailyIfDueAsync_CreatesAtMostOneBackupPerTwentyFourHours()
    {
        await using var database = new SqliteTestDatabase();
        await database.InitializeAsync();
        await using var context = database.CreateContext();
        var now = new DateTimeOffset(2026, 11, 10, 12, 0, 0, TimeSpan.Zero);
        var service = new SqliteBackupService(
            context,
            new FixedTimeProvider(now),
            new TestRemovableDriveCatalog());

        var first = await service.CreateDailyIfDueAsync(TestContext.Current.CancellationToken);
        var second = await service.CreateDailyIfDueAsync(TestContext.Current.CancellationToken);

        first.IsSuccess.ShouldBeTrue();
        first.Value.ShouldNotBeNull();
        second.IsSuccess.ShouldBeTrue();
        second.Value.ShouldBeNull();

        var afterInterval = new SqliteBackupService(
            context,
            new FixedTimeProvider(now.AddHours(25)),
            new TestRemovableDriveCatalog());
        var third = await afterInterval.CreateDailyIfDueAsync(TestContext.Current.CancellationToken);
        third.IsSuccess.ShouldBeTrue();
        third.Value.ShouldNotBeNull();
    }

    [Fact]
    public async Task CreateAsync_WhenUsbCopyFails_ReportsFailureAndKeepsLocalBackup()
    {
        await using var database = new SqliteTestDatabase();
        await database.InitializeAsync();
        var removablePath = Path.Combine(
            Path.GetTempPath(),
            $"utech-test-usb-file-{Guid.NewGuid():N}");
        File.WriteAllText(removablePath, "not a directory");
        try
        {
            await using var context = database.CreateContext();
            var service = new SqliteBackupService(
                context,
                TimeProvider.System,
                new TestRemovableDriveCatalog(removablePath));

            var result = await service.CreateAsync(
                BackupReason.Manual,
                TestContext.Current.CancellationToken);

            result.IsSuccess.ShouldBeTrue();
            File.Exists(result.Value.LocalPath).ShouldBeTrue();
            result.Value.RemovableDrivesDetected.ShouldBe(1);
            result.Value.RemovableCopiesCreated.ShouldBe(0);
            result.Value.RemovableCopyFailures.ShouldBe(1);
        }
        finally
        {
            File.Delete(removablePath);
        }
    }

    [Fact]
    public async Task CreateAsync_RetainsThirtyRecentBackupsAndOneForOlderMonth()
    {
        await using var database = new SqliteTestDatabase();
        await database.InitializeAsync();
        await using var context = database.CreateContext();
        var now = new DateTimeOffset(2026, 11, 10, 12, 0, 0, TimeSpan.Zero);
        var backupDirectory = Path.Combine(
            Path.GetDirectoryName(database.DatabasePath)!,
            "backups");
        Directory.CreateDirectory(backupDirectory);
        var olderMonthlyBackup = Path.Combine(backupDirectory, "utech-backup-daily-old.db");
        File.WriteAllText(olderMonthlyBackup, "snapshot");
        File.SetLastWriteTimeUtc(olderMonthlyBackup, now.AddMonths(-2).UtcDateTime);
        var migrationBackup = Path.Combine(backupDirectory, "utech-before-migration-preserve.db");
        File.WriteAllText(migrationBackup, "snapshot");
        for (var index = 0; index < 35; index++)
        {
            var path = Path.Combine(backupDirectory, $"utech-backup-manual-{index:D2}.db");
            File.WriteAllText(path, "snapshot");
            File.SetLastWriteTimeUtc(path, now.AddMinutes(-index).UtcDateTime);
        }

        var service = new SqliteBackupService(
            context,
            new FixedTimeProvider(now),
            new TestRemovableDriveCatalog());

        var result = await service.CreateAsync(
            BackupReason.Manual,
            TestContext.Current.CancellationToken);

        result.IsSuccess.ShouldBeTrue();
        var retainedBackups = Directory.GetFiles(backupDirectory, "utech-backup-*.db");
        retainedBackups.Length.ShouldBe(31);
        retainedBackups.ShouldContain(olderMonthlyBackup);
        File.Exists(migrationBackup).ShouldBeTrue();
    }

    [Fact]
    public void WindowsRemovableDriveCatalog_ReturnsOnlyRootedDrivePaths()
    {
        var roots = new WindowsRemovableDriveCatalog().GetReadyDriveRoots();

        roots.All(root => Path.IsPathRooted(root)).ShouldBeTrue();
    }

    private sealed class FixedTimeProvider(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }

    private sealed class TestRemovableDriveCatalog(params string[] roots) : IRemovableDriveCatalog
    {
        public IReadOnlyList<string> GetReadyDriveRoots() => roots;
    }
}
