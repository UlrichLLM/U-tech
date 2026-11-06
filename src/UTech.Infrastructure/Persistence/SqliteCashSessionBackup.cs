using System.IO;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using UTech.Application.Abstractions;
using UTech.Domain.Common;

namespace UTech.Infrastructure.Persistence;

public sealed class SqliteCashSessionBackup(
    UTechDbContext context,
    TimeProvider timeProvider) : ICashSessionBackup
{
    public async Task<Result<string>> CreateAfterCloseAsync(CancellationToken cancellationToken)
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
            var databasePath = Path.GetFullPath(connectionString.DataSource);
            var backupPath = await SqliteDatabaseBackup.CreateAsync(
                connection,
                databasePath,
                "utech-after-close",
                timeProvider,
                cancellationToken);
            return Result<string>.Success(backupPath);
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

    private static Result<string> Failure() =>
        Result<string>.Failure(new Error(
            "Cash.Session.BackupFailed",
            "La clôture est enregistrée, mais la sauvegarde automatique a échoué."));
}
