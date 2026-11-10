using System.Globalization;
using System.IO;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using UTech.Application.Abstractions;
using UTech.Domain.Common;

namespace UTech.Infrastructure.Persistence;

public sealed class SqliteApplicationResetService(
    UTechDbContext context,
    string dataDirectory,
    TimeProvider timeProvider) : IApplicationResetService
{
    private readonly string _dataDirectory = Path.GetFullPath(dataDirectory);

    public async Task<Result<ApplicationResetInfo>> ResetAsync(CancellationToken cancellationToken)
    {
        var connection = (SqliteConnection)context.Database.GetDbConnection();
        var connectionString = new SqliteConnectionStringBuilder(connection.ConnectionString);
        if (connectionString.Mode == SqliteOpenMode.Memory
            || string.IsNullOrWhiteSpace(connectionString.DataSource))
        {
            return Failure("Reset.UnsupportedDatabase", "La base de données ne permet pas une réinitialisation.");
        }

        var databasePath = Path.GetFullPath(connectionString.DataSource);
        if (!string.Equals(
            Path.GetDirectoryName(databasePath),
            _dataDirectory,
            StringComparison.OrdinalIgnoreCase))
        {
            return Failure("Reset.InvalidDataDirectory", "Le dossier de données de l'application est invalide.");
        }

        var backupDirectory = Path.Combine(_dataDirectory, "Backups");
        var backupPath = Path.Combine(
            backupDirectory,
            $"PreReset_{timeProvider.GetUtcNow():yyyyMMddHHmmssfff}-{Guid.NewGuid():N}.bak");
        try
        {
            await SqliteDatabaseBackup.CreateAsync(connection, backupPath, cancellationToken);
            await VerifyBackupAsync(backupPath, cancellationToken);
        }
        catch (Exception exception) when (exception is IOException
            or UnauthorizedAccessException
            or SqliteException
            or InvalidOperationException)
        {
            return Failure("Reset.BackupFailed", "La sauvegarde préalable a échoué. Aucune donnée n'a été supprimée.");
        }

        try
        {
            await ReplaceDatabaseWithFactoryDataAsync(connection, databasePath);
        }
        catch (Exception resetException) when (resetException is IOException
            or UnauthorizedAccessException
            or SqliteException
            or DbUpdateException
            or InvalidOperationException)
        {
            try
            {
                await SqliteMigrationCoordinator.RestoreAsync(context, backupPath, CancellationToken.None);
            }
            catch (Exception restoreException) when (restoreException is IOException
                or UnauthorizedAccessException
                or SqliteException
                or InvalidOperationException)
            {
                return Failure(
                    "Reset.RestoreFailed",
                    $"La réinitialisation a échoué et la base n'a pas pu être restaurée. Sauvegarde : {backupPath}");
            }

            return Failure(
                "Reset.RecreationFailed",
                $"La réinitialisation a échoué. La base précédente a été restaurée. Sauvegarde : {backupPath}");
        }

        var imageCleanupWarning = !DeleteProductImages();
        return Result<ApplicationResetInfo>.Success(
            new ApplicationResetInfo(backupPath, imageCleanupWarning));
    }

    private async Task ReplaceDatabaseWithFactoryDataAsync(
        SqliteConnection connection,
        string databasePath)
    {
        await context.Database.CloseConnectionAsync();
        SqliteConnection.ClearPool(connection);
        File.Delete(databasePath);
        DeleteIfExists($"{databasePath}-wal");
        DeleteIfExists($"{databasePath}-shm");
        await context.Database.MigrateAsync(CancellationToken.None);
    }

    private static async Task VerifyBackupAsync(string backupPath, CancellationToken cancellationToken)
    {
        var backupConnectionString = new SqliteConnectionStringBuilder
        {
            DataSource = backupPath,
            Mode = SqliteOpenMode.ReadOnly,
            Pooling = false
        }.ConnectionString;
        await using var backupConnection = new SqliteConnection(backupConnectionString);
        await backupConnection.OpenAsync(cancellationToken);
        await using var command = backupConnection.CreateCommand();
        command.CommandText = "PRAGMA integrity_check;";
        var integrity = Convert.ToString(
            await command.ExecuteScalarAsync(cancellationToken),
            CultureInfo.InvariantCulture);
        if (!string.Equals(integrity, "ok", StringComparison.Ordinal))
        {
            throw new SqliteException("The pre-reset database backup failed its integrity check.", 11);
        }
    }

    private bool DeleteProductImages()
    {
        var imageDirectory = Path.Combine(_dataDirectory, "images", "products");
        try
        {
            if (Directory.Exists(imageDirectory))
            {
                Directory.Delete(imageDirectory, recursive: true);
            }

            return true;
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

    private static void DeleteIfExists(string path)
    {
        if (File.Exists(path))
        {
            File.Delete(path);
        }
    }

    private static Result<ApplicationResetInfo> Failure(string code, string message) =>
        Result<ApplicationResetInfo>.Failure(new Error(code, message));
}
