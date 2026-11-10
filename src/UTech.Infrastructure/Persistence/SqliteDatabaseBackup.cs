using System.Data;
using System.IO;
using Microsoft.Data.Sqlite;

namespace UTech.Infrastructure.Persistence;

internal static class SqliteDatabaseBackup
{
    public static async Task<string> CreateAsync(
        SqliteConnection databaseConnection,
        string backupPath,
        CancellationToken cancellationToken)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(backupPath)!);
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
        catch
        {
            if (File.Exists(backupPath))
            {
                File.Delete(backupPath);
            }

            throw;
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
