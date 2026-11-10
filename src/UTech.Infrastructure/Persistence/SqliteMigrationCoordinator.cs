using System.IO;
using System.Runtime.ExceptionServices;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace UTech.Infrastructure.Persistence;

public sealed class SqliteMigrationCoordinator(TimeProvider timeProvider)
{
    public async Task MigrateAsync(
        UTechDbContext context,
        CancellationToken cancellationToken)
    {
        var databaseConnection = (SqliteConnection)context.Database.GetDbConnection();
        var connectionString = new SqliteConnectionStringBuilder(databaseConnection.ConnectionString);
        if (connectionString.Mode == SqliteOpenMode.Memory
            || string.IsNullOrWhiteSpace(connectionString.DataSource))
        {
            await context.Database.MigrateAsync(cancellationToken);
            return;
        }

        var databasePath = Path.GetFullPath(connectionString.DataSource);
        var databaseExisted = File.Exists(databasePath)
            && new FileInfo(databasePath).Length > 0;
        var pendingMigrations = await context.Database.GetPendingMigrationsAsync(cancellationToken);
        if (!pendingMigrations.Any())
        {
            return;
        }

        if (!databaseExisted)
        {
            await context.Database.MigrateAsync(cancellationToken);
            return;
        }

        var backupDirectory = Path.Combine(Path.GetDirectoryName(databasePath)!, "backups");
        var backupPath = Path.Combine(
            backupDirectory,
            $"utech-before-migration-{timeProvider.GetUtcNow():yyyyMMddHHmmssfff}-{Guid.NewGuid():N}.db");
        await SqliteDatabaseBackup.CreateAsync(databaseConnection, backupPath, cancellationToken);

        try
        {
            await context.Database.MigrateAsync(cancellationToken);
        }
        catch (Exception migrationException)
        {
            try
            {
                await RestoreAsync(context, backupPath, CancellationToken.None);
            }
            catch (Exception restoreException)
            {
                throw new AggregateException(
                    $"Migration failed and the SQLite backup at '{backupPath}' could not be restored.",
                    migrationException,
                    restoreException);
            }

            ExceptionDispatchInfo.Capture(migrationException).Throw();
            throw;
        }
    }

    public static async Task RestoreAsync(
        UTechDbContext context,
        string backupPath,
        CancellationToken cancellationToken)
    {
        if (!File.Exists(backupPath))
        {
            throw new FileNotFoundException("The SQLite backup file does not exist.", backupPath);
        }

        var databaseConnection = (SqliteConnection)context.Database.GetDbConnection();
        var connectionString = new SqliteConnectionStringBuilder(databaseConnection.ConnectionString);
        if (connectionString.Mode == SqliteOpenMode.Memory
            || string.IsNullOrWhiteSpace(connectionString.DataSource))
        {
            throw new InvalidOperationException("An in-memory SQLite database cannot be restored from a file.");
        }

        var databasePath = Path.GetFullPath(connectionString.DataSource);
        await context.Database.CloseConnectionAsync();
        SqliteConnection.ClearPool(databaseConnection);

        var backupConnectionString = new SqliteConnectionStringBuilder
        {
            DataSource = backupPath,
            Mode = SqliteOpenMode.ReadOnly,
            Pooling = false
        }.ConnectionString;
        var restoredConnectionString = new SqliteConnectionStringBuilder
        {
            DataSource = databasePath,
            Mode = SqliteOpenMode.ReadWriteCreate,
            Pooling = false
        }.ConnectionString;

        await using var backupConnection = new SqliteConnection(backupConnectionString);
        await using var restoredConnection = new SqliteConnection(restoredConnectionString);
        await backupConnection.OpenAsync(cancellationToken);
        await restoredConnection.OpenAsync(cancellationToken);
        backupConnection.BackupDatabase(restoredConnection);
    }

}
