using Shouldly;
using UTech.Application.Features.Audit;
using UTech.Domain.Identity;
using UTech.Infrastructure.Persistence;
using UTech.Infrastructure.Persistence.Entities;
using UTech.Infrastructure.Tests.Support;

namespace UTech.Infrastructure.Tests.Audit;

public sealed class EfAuditLogStoreTests
{
    private static readonly DateTime AtUtc = new(2026, 11, 5, 8, 0, 0, DateTimeKind.Utc);

    [Fact]
    public async Task Get_ReturnsNewestFirstWithUserDisplayName()
    {
        await using var database = new SqliteTestDatabase();
        await database.InitializeAsync();
        var ownerId = await CreateUserAsync(database, "owner", "Proprietaire");
        await AddAuditAsync(database, AtUtc.AddHours(-2), ownerId, "SaleCompleted", "Sale", 10);
        await AddAuditAsync(database, AtUtc, null, "SignInFailed", "User", null);
        await using var context = database.CreateContext();
        var store = new EfAuditLogStore(context);

        var page = await store.GetAsync(
            new AuditLogQuery(null, null, null, null, 0, 25),
            TestContext.Current.CancellationToken);

        page.TotalCount.ShouldBe(2);
        page.Items.Select(item => item.Action)
            .ShouldBe(["SignInFailed", "SaleCompleted"]);
        page.Items[1].UserName.ShouldBe("Proprietaire");
        page.Items[0].UserName.ShouldBeNull();
    }

    [Fact]
    public async Task Get_FiltersByBusinessDateUserActionAndReturnsRequestedPage()
    {
        await using var database = new SqliteTestDatabase();
        await database.InitializeAsync();
        var ownerId = await CreateUserAsync(database, "owner", "Proprietaire");
        var sellerId = await CreateUserAsync(database, "seller", "Vendeur");
        // 2026-11-04 20:00 UTC is 2026-11-04 23:00 in Antananarivo.
        await AddAuditAsync(database, new DateTime(2026, 11, 4, 20, 0, 0, DateTimeKind.Utc), ownerId, "ProductUpdated", "Product", 1);
        // 2026-11-04 22:00 UTC is 2026-11-05 01:00 in Antananarivo.
        var firstId = await AddAuditAsync(database, new DateTime(2026, 11, 4, 22, 0, 0, DateTimeKind.Utc), sellerId, "SaleCompleted", "Sale", 2);
        var secondId = await AddAuditAsync(database, new DateTime(2026, 11, 5, 8, 0, 0, DateTimeKind.Utc), sellerId, "SaleCompleted", "Sale", 3);
        await AddAuditAsync(database, new DateTime(2026, 11, 5, 22, 0, 0, DateTimeKind.Utc), sellerId, "SaleCompleted", "Sale", 4);
        await using var context = database.CreateContext();
        var store = new EfAuditLogStore(context);

        var page = await store.GetAsync(
            new AuditLogQuery(
                new DateOnly(2026, 11, 5),
                new DateOnly(2026, 11, 5),
                sellerId,
                "Sale",
                0,
                1),
            TestContext.Current.CancellationToken);

        page.TotalCount.ShouldBe(2);
        page.Items.Select(item => item.Id).ShouldBe([secondId]);
        page.Items[0].Id.ShouldNotBe(firstId);
    }

    private static async Task<long> CreateUserAsync(
        SqliteTestDatabase database,
        string username,
        string displayName)
    {
        await using var context = database.CreateContext();
        var user = User.Create(
            username,
            displayName,
            Role.Seller,
            new PasswordHash("hash", "salt", 600_000),
            AtUtc).Value;
        context.Users.Add(user);
        await context.SaveChangesAsync(TestContext.Current.CancellationToken);
        return user.Id;
    }

    private static async Task<long> AddAuditAsync(
        SqliteTestDatabase database,
        DateTime atUtc,
        long? userId,
        string action,
        string entityType,
        long? entityId)
    {
        await using var context = database.CreateContext();
        var log = new AuditLog
        {
            AtUtc = atUtc,
            UserId = userId,
            Action = action,
            EntityType = entityType,
            EntityId = entityId
        };
        context.AuditLogs.Add(log);
        await context.SaveChangesAsync(TestContext.Current.CancellationToken);
        return log.Id;
    }
}
