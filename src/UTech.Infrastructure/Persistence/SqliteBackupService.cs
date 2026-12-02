using System.Data;
using System.IO;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using UTech.Application.Abstractions;
using UTech.Domain.Common;

namespace UTech.Infrastructure.Persistence;

public sealed class SqliteBackupService(
    UTechDbContext context,
    TimeProvider timeProvider,
    IRemovableDriveCatalog removableDriveCatalog) : IBackupService
{
    private static readonly TimeSpan DailyInterval = TimeSpan.FromHours(24);
    private const int RecentBackupCount = 30;
    private const string BackupFilePattern = "utech-backup-*.db";

    public async Task<Result<BackupInfo>> CreateAsync(
        BackupReason reason,
        CancellationToken cancellationToken)
    {
        var connection = (SqliteConnection)context.Database.GetDbConnection();
        var connectionString = new SqliteConnectionStringBuilder(connection.ConnectionString);
        if (connectionString.Mode == SqliteOpenMode.Memory
            || string.IsNullOrWhiteSpace(connectionString.DataSource))
        {
            return Failure();
        }

        try
        {
            var createdAtUtc = timeProvider.GetUtcNow();
            var databasePath = Path.GetFullPath(connectionString.DataSource);
            var backupPath = Path.Combine(
                GetBackupDirectory(databasePath),
                $"utech-backup-{reason.ToString().ToLowerInvariant()}-{createdAtUtc:yyyyMMddHHmmssfff}-{Guid.NewGuid():N}.db");
            await SqliteDatabaseBackup.CreateAsync(connection, backupPath, cancellationToken);
            File.SetLastWriteTimeUtc(backupPath, createdAtUtc.UtcDateTime);
            var removableCopies = CopyToRemovableDrives(backupPath);
            var retentionWarning = removableCopies.RetentionWarning
                || !ApplyRetention(GetBackupDirectory(databasePath));

            return Result<BackupInfo>.Success(new BackupInfo(
                backupPath,
                createdAtUtc,
                removableCopies.DriveCount,
                removableCopies.CopiesCreated,
                removableCopies.CopyFailures,
                retentionWarning));
        }
        catch (IOException)
        {
            return Failure();
        }
        catch (UnauthorizedAccessException)
        {
            return Failure();
        }
        catch (SqliteException)
        {
            return Failure();
        }
    }

    public async Task<Result<BackupRestoreInfo>> RestoreAsync(
        string backupPath,
        CancellationToken cancellationToken)
    {
        if (!File.Exists(backupPath))
        {
            return RestoreFailure(
                "Backup.FileNotFound",
                "Le fichier de sauvegarde sélectionné est introuvable.");
        }

        try
        {
            bool integrityOk;
            try
            {
                integrityOk = await SqliteDatabaseBackup.VerifyIntegrityAsync(
                    backupPath,
                    cancellationToken);
            }
            catch (SqliteException)
            {
                integrityOk = false;
            }

            if (!integrityOk)
            {
                return RestoreFailure(
                    "Backup.Corrupt",
                    "La sauvegarde sélectionnée est corrompue et ne peut pas être restaurée.");
            }

            var safetyBackup = await CreateAsync(BackupReason.Manual, cancellationToken);
            if (!safetyBackup.IsSuccess)
            {
                return Result<BackupRestoreInfo>.Failure(safetyBackup.Error);
            }

            try
            {
                await SqliteMigrationCoordinator.RestoreAsync(
                    context,
                    backupPath,
                    cancellationToken);
                await new SqliteMigrationCoordinator(timeProvider)
                    .MigrateAsync(context, cancellationToken);
            }
            catch (Exception exception) when (exception is IOException
                or UnauthorizedAccessException
                or SqliteException
                or DbUpdateException
                or InvalidOperationException
                or AggregateException)
            {
                return RestoreFailure(
                    "Backup.RestoreFailed",
                    $"La restauration a échoué. La sauvegarde de sécurité est conservée : {safetyBackup.Value.LocalPath}");
            }

            return Result<BackupRestoreInfo>.Success(
                new BackupRestoreInfo(Path.GetFullPath(backupPath), safetyBackup.Value.LocalPath));
        }
        catch (Exception exception) when (exception is IOException
            or UnauthorizedAccessException
            or SqliteException
            or InvalidOperationException)
        {
            return RestoreFailure(
                "Backup.RestoreFailed",
                "La restauration de la sauvegarde a échoué.");
        }
    }

    public async Task<Result<BackupInfo?>> CreateDailyIfDueAsync(
        CancellationToken cancellationToken)
    {
        var connection = (SqliteConnection)context.Database.GetDbConnection();
        var connectionString = new SqliteConnectionStringBuilder(connection.ConnectionString);
        if (connectionString.Mode == SqliteOpenMode.Memory
            || string.IsNullOrWhiteSpace(connectionString.DataSource))
        {
            return Result<BackupInfo?>.Failure(new Error(
                "Backup.UnsupportedDatabase",
                "La base de données ne permet pas de créer une sauvegarde persistante."));
        }

        try
        {
            var backupDirectory = GetBackupDirectory(connectionString.DataSource);
            if (Directory.Exists(backupDirectory))
            {
                var latestBackup = Directory.GetFiles(backupDirectory, BackupFilePattern)
                    .Select(path => File.GetLastWriteTimeUtc(path))
                    .DefaultIfEmpty(DateTime.MinValue)
                    .Max();
                if (latestBackup != DateTime.MinValue
                    && timeProvider.GetUtcNow() - new DateTimeOffset(latestBackup, TimeSpan.Zero)
                        < DailyInterval)
                {
                    return Result<BackupInfo?>.Success(null);
                }
            }

            var result = await CreateAsync(BackupReason.Daily, cancellationToken);
            return result.IsSuccess
                ? Result<BackupInfo?>.Success(result.Value)
                : Result<BackupInfo?>.Failure(result.Error);
        }
        catch (IOException)
        {
            return Result<BackupInfo?>.Failure(new Error(
                "Backup.CreateFailed",
                "La sauvegarde automatique n'a pas pu être créée."));
        }
        catch (UnauthorizedAccessException)
        {
            return Result<BackupInfo?>.Failure(new Error(
                "Backup.CreateFailed",
                "La sauvegarde automatique n'a pas pu être créée."));
        }
    }

    private (int DriveCount, int CopiesCreated, int CopyFailures, bool RetentionWarning)
        CopyToRemovableDrives(
        string backupPath)
    {
        IReadOnlyList<string> driveRoots;
        try
        {
            driveRoots = removableDriveCatalog.GetReadyDriveRoots();
        }
        catch (IOException)
        {
            return (0, 0, 1, false);
        }
        catch (UnauthorizedAccessException)
        {
            return (0, 0, 1, false);
        }

        var copiesCreated = 0;
        var copyFailures = 0;
        var retentionWarning = false;
        foreach (var driveRoot in driveRoots)
        {
            try
            {
                var destinationDirectory = Path.Combine(driveRoot, "U-tech", "backups");
                Directory.CreateDirectory(destinationDirectory);
                File.Copy(
                    backupPath,
                    Path.Combine(destinationDirectory, Path.GetFileName(backupPath)));
                copiesCreated++;
                if (!ApplyRetention(destinationDirectory))
                {
                    retentionWarning = true;
                }
            }
            catch (IOException)
            {
                copyFailures++;
            }
            catch (UnauthorizedAccessException)
            {
                copyFailures++;
            }
        }

        return (driveRoots.Count, copiesCreated, copyFailures, retentionWarning);
    }

    private static bool ApplyRetention(string backupDirectory)
    {
        try
        {
            if (!Directory.Exists(backupDirectory))
            {
                return true;
            }

            var backups = Directory.GetFiles(backupDirectory, BackupFilePattern)
                .Select(path => new
                {
                    Path = path,
                    LastWriteUtc = File.GetLastWriteTimeUtc(path)
                })
                .OrderByDescending(backup => backup.LastWriteUtc)
                .ToArray();
            var retained = backups.Take(RecentBackupCount)
                .Select(backup => backup.Path)
                .ToHashSet(StringComparer.OrdinalIgnoreCase);
            foreach (var monthlyBackup in backups
                .GroupBy(backup => (backup.LastWriteUtc.Year, backup.LastWriteUtc.Month))
                .Select(group => group.First()))
            {
                retained.Add(monthlyBackup.Path);
            }

            var success = true;
            foreach (var backup in backups.Where(backup => !retained.Contains(backup.Path)))
            {
                try
                {
                    File.Delete(backup.Path);
                }
                catch (IOException)
                {
                    success = false;
                }
                catch (UnauthorizedAccessException)
                {
                    success = false;
                }
            }

            return success;
        }
        catch (IOException)
        {
            return false;
        }
        catch (UnauthorizedAccessException)
        {
            return false;
        }
    }

    private static string GetBackupDirectory(string databasePath) =>
        Path.Combine(Path.GetDirectoryName(Path.GetFullPath(databasePath))!, "backups");

    private static Result<BackupInfo> Failure() =>
        Result<BackupInfo>.Failure(new Error(
            "Backup.CreateFailed",
            "La sauvegarde locale n'a pas pu être créée."));

    private static Result<BackupRestoreInfo> RestoreFailure(string code, string message) =>
        Result<BackupRestoreInfo>.Failure(new Error(code, message));
}
