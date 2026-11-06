using Microsoft.EntityFrameworkCore;
using Shouldly;
using UTech.Infrastructure.Tests.Support;

namespace UTech.Infrastructure.Tests.Invoices;

public sealed class InvoicePersistenceTests
{
    [Fact]
    public async Task Migration_AddsInvoicesTable()
    {
        await using var database = new SqliteTestDatabase();
        await database.InitializeAsync();
        await using var context = database.CreateContext();
        await context.Database.OpenConnectionAsync(TestContext.Current.CancellationToken);

        var connection = context.Database.GetDbConnection();
        await using var command = connection.CreateCommand();
        command.CommandText =
            "SELECT COUNT(*) FROM sqlite_master WHERE type = 'table' AND name = 'Invoices';";

        Convert.ToInt32(
                await command.ExecuteScalarAsync(TestContext.Current.CancellationToken),
                System.Globalization.CultureInfo.InvariantCulture)
            .ShouldBe(1);
    }
}
