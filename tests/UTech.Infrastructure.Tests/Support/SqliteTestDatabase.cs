using System.Data;
using System.Globalization;
using System.IO;
using Microsoft.EntityFrameworkCore;
using UTech.Infrastructure.Persistence;

namespace UTech.Infrastructure.Tests.Support;

public sealed class SqliteTestDatabase : IAsyncLifetime
{
    private readonly string? _migrationTarget;
    private readonly string _directory = Path.Combine(
        Path.GetTempPath(),
        $"utech-test-{Guid.NewGuid():N}");
    private readonly string _path;
    private readonly SqliteConnectionInterceptor _interceptor = new();

    public SqliteTestDatabase(string? migrationTarget = null)
    {
        _migrationTarget = migrationTarget;
        _path = Path.Combine(_directory, "utech.db");
        Directory.CreateDirectory(_directory);
    }

    public string DatabasePath => _path;

    public UTechDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<UTechDbContext>()
            .UseSqlite($"Data Source={_path};Pooling=False")
            .AddInterceptors(_interceptor)
            .Options;

        return new UTechDbContext(options);
    }

    public async Task<long> InsertLegacyUserAsync(
        string username,
        string displayName,
        DateTime createdAtUtc,
        CancellationToken cancellationToken)
    {
        await using var context = CreateContext();
        await context.Database.OpenConnectionAsync(cancellationToken);
        var connection = context.Database.GetDbConnection();
        await using var command = connection.CreateCommand();
        command.CommandText =
            """
            INSERT INTO "Users"
                ("Username", "DisplayName", "Role", "PasswordHash", "PasswordSalt",
                 "PasswordIterations", "IsActive", "FailedAttempts", "LockedUntilUtc",
                 "MustChangePassword", "CreatedAtUtc")
            VALUES
                (@username, @displayName, 'Owner', 'legacy-hash', 'legacy-salt',
                 600000, 1, 0, NULL, 0, @createdAtUtc);
            """;
        AddParameter(command, "@username", username, DbType.String);
        AddParameter(command, "@displayName", displayName, DbType.String);
        AddParameter(command, "@createdAtUtc", createdAtUtc, DbType.DateTime);
        await command.ExecuteNonQueryAsync(cancellationToken);

        command.CommandText = "SELECT last_insert_rowid();";
        return Convert.ToInt64(
            await command.ExecuteScalarAsync(cancellationToken),
            CultureInfo.InvariantCulture);
    }

    public async ValueTask InitializeAsync()
    {
        Directory.CreateDirectory(_directory);
        await using var context = CreateContext();
        await context.Database.MigrateAsync(_migrationTarget);
    }

    public ValueTask DisposeAsync()
    {
        DeleteIfExists(_path);
        DeleteIfExists($"{_path}-wal");
        DeleteIfExists($"{_path}-shm");
        var backupDirectory = Path.Combine(_directory, "backups");
        if (Directory.Exists(backupDirectory))
        {
            Directory.Delete(backupDirectory, recursive: true);
        }

        var resetBackupDirectory = Path.Combine(_directory, "Backups");
        if (Directory.Exists(resetBackupDirectory))
        {
            Directory.Delete(resetBackupDirectory, recursive: true);
        }
        else
        {
            DeleteIfExists(resetBackupDirectory);
        }

        var imageDirectory = Path.Combine(_directory, "images");
        if (Directory.Exists(imageDirectory))
        {
            Directory.Delete(imageDirectory, recursive: true);
        }

        if (Directory.Exists(_directory))
        {
            Directory.Delete(_directory, recursive: true);
        }

        return ValueTask.CompletedTask;
    }

    private static void DeleteIfExists(string path)
    {
        if (File.Exists(path))
        {
            File.Delete(path);
        }
    }

    private static void AddParameter(
        System.Data.Common.DbCommand command,
        string name,
        object value,
        DbType type)
    {
        var parameter = command.CreateParameter();
        parameter.ParameterName = name;
        parameter.DbType = type;
        parameter.Value = value;
        command.Parameters.Add(parameter);
    }
}
