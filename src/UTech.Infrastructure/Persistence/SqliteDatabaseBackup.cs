using System.Data;
using System.IO;
using Microsoft.Data.Sqlite;

namespace UTech.Infrastructure.Persistence;

internal static class SqliteDatabaseBackup
{
    public static async Task<string> CreateAsync(
        SqliteConnection databaseConnection,
        string databasePath,
        string filePrefix,
        TimeProvider timeProvider,
        CancellationToken cancellationToken)
    {
        var backupDirectory = Path.Combine(Path.GetDirectoryName(databasePath)!, "backups");
        Directory.CreateDirectory(backupDirectory);
        var backupPath = Path.Combine(
            backupDirectory,
            $"{filePrefix}-{timeProvider.GetUtcNow():yyyyMMddHHmmssfff}-{Guid.NewGuid():N}.db");
        var openedHere = databaseConnection.State != ConnectionState.Open;
        if (openedHere)
        {
            await databaseConnection.OpenAsync(cancellationToken);
        }

        try
        {
            var backupConnectionString = new SqliteConnectionStringBuilder
            {
                DataSource = backupPath,
                Mode = SqliteOpenMode.ReadWriteCreate,
                Pooling = false
            }.ConnectionString;
            await using var backupConnection = new SqliteConnection(backupConnectionString);
            await backupConnection.OpenAsync(cancellationToken);
            databaseConnection.BackupDatabase(backupConnection);
            return backupPath;
        }
        finally
        {
            if (openedHere)
            {
                await databaseConnection.CloseAsync();
            }
        }
    }
}
