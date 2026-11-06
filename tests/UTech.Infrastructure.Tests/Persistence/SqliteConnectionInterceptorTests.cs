using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Shouldly;
using UTech.Infrastructure.Tests.Support;

namespace UTech.Infrastructure.Tests.Persistence;

public sealed class SqliteConnectionInterceptorTests
{
    [Fact]
    public async Task ConnectionOpened_AppliesRequiredPragmas()
    {
        await using var database = new SqliteTestDatabase();
        await database.InitializeAsync();
        await using var context = database.CreateContext();
        var connection = (SqliteConnection)context.Database.GetDbConnection();
        await context.Database.OpenConnectionAsync(TestContext.Current.CancellationToken);

        (await ReadPragmaAsync(connection, "journal_mode")).ShouldBe("wal");
        (await ReadPragmaAsync(connection, "synchronous")).ShouldBe("2");
        (await ReadPragmaAsync(connection, "foreign_keys")).ShouldBe("1");
        (await ReadPragmaAsync(connection, "busy_timeout")).ShouldBe("5000");
    }

    [Fact]
    public async Task ConnectionOpenedSynchronously_AppliesRequiredPragmas()
    {
        await using var database = new SqliteTestDatabase();
        await database.InitializeAsync();
        await using var context = database.CreateContext();
        var connection = (SqliteConnection)context.Database.GetDbConnection();
        context.Database.OpenConnection();

        ReadPragma(connection, "journal_mode").ShouldBe("wal");
        ReadPragma(connection, "synchronous").ShouldBe("2");
        ReadPragma(connection, "foreign_keys").ShouldBe("1");
        ReadPragma(connection, "busy_timeout").ShouldBe("5000");
    }

    private static async Task<string> ReadPragmaAsync(SqliteConnection connection, string name)
    {
        await using var command = connection.CreateCommand();
        command.CommandText = $"PRAGMA {name};";
        return (await command.ExecuteScalarAsync())?.ToString() ?? string.Empty;
    }

    private static string ReadPragma(SqliteConnection connection, string name)
    {
        using var command = connection.CreateCommand();
        command.CommandText = $"PRAGMA {name};";
        return command.ExecuteScalar()?.ToString() ?? string.Empty;
    }
}
