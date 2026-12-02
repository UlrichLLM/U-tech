using System.Data;
using System.IO;
using Microsoft.Data.Sqlite;

namespace UTech.Infrastructure.Persistence;

internal static class SqliteDatabaseBackup
{
    public static async Task<bool> VerifyIntegrityAsync(
        string databasePath,
        CancellationToken cancellationToken)
    {
        var connectionString = new SqliteConnectionStringBuilder
        {
            DataSource = databasePath,
            Mode = SqliteOpenMode.ReadOnly,
            Pooling = false
        }.ConnectionString;
        await using var connection = new SqliteConnection(connectionString);
        await connection.OpenAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = "PRAGMA integrity_check;";
        var integrity = Convert.ToString(
            await command.ExecuteScalarAsync(cancellationToken),
            System.Globalization.CultureInfo.InvariantCulture);
        return string.Equals(integrity, "ok", StringComparison.Ordinal);
    }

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
