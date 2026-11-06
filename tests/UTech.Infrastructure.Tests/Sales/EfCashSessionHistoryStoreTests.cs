using Shouldly;
using UTech.Application.Features.Cash;
using UTech.Domain.Identity;
using UTech.Infrastructure.Persistence;
using UTech.Infrastructure.Persistence.Entities;
using UTech.Infrastructure.Tests.Support;

namespace UTech.Infrastructure.Tests.Sales;

public sealed class EfCashSessionHistoryStoreTests
{
    private static readonly DateTime AtUtc = new(2026, 11, 5, 8, 0, 0, DateTimeKind.Utc);

    [Fact]
    public async Task GetHistory_IncludesOpenClosedDiscrepanciesAndReceiptStateInNewestFirstOrder()
    {
        await using var database = new SqliteTestDatabase();
        await database.InitializeAsync();
        var (ownerId, sellerId) = await CreateUsersAsync(database);
        var confirmedSessionId = await CreateSessionAsync(
            database,
            sellerId,
            new DateOnly(2026, 11, 3),
            AtUtc.AddDays(-2),
            "Closed",
            2_000);
        var pendingSessionId = await CreateSessionAsync(
            database,
            sellerId,
            new DateOnly(2026, 11, 4),
            AtUtc.AddDays(-1),
            "Closed",
            -1_000);
        var openSessionId = await CreateSessionAsync(
            database,
            sellerId,
            new DateOnly(2026, 11, 5),
            AtUtc,
            "Open",
            null);
        await AddRemittanceAsync(database, confirmedSessionId, ownerId, ownerId, 11_000, AtUtc);
        await AddRemittanceAsync(database, pendingSessionId, sellerId, ownerId, 8_000, null);
        await using var context = database.CreateContext();
        var store = new EfCashSessionHistoryStore(context);

        var page = await store.GetHistoryAsync(
            new CashSessionHistoryQuery(null, null, null, 0, 25),
            TestContext.Current.CancellationToken);

        page.TotalCount.ShouldBe(3);
        page.Items.Select(item => item.SessionId)
            .ShouldBe([openSessionId, pendingSessionId, confirmedSessionId]);
        page.Items[0].IsOpen.ShouldBeTrue();
        page.Items[1].VarianceAr.ShouldBe(-1_000);
        page.Items[1].VarianceReason.ShouldBe("Écart de caisse");
        page.Items[1].RemittanceAr.ShouldBe(8_000);
        page.Items[1].RemittanceConfirmedAtUtc.ShouldBeNull();
        page.Items[2].RemittanceConfirmedAtUtc.ShouldBe(AtUtc);
        page.Items[2].RemittanceConfirmedByName.ShouldBe("Propriétaire");
    }

    [Fact]
    public async Task GetHistory_FiltersByDateAndOpenedByAndReturnsRequestedPage()
    {
        await using var database = new SqliteTestDatabase();
        await database.InitializeAsync();
        var (_, sellerId) = await CreateUsersAsync(database);
        var otherSellerId = await CreateSellerAsync(database, "other", "Autre vendeur");
        await CreateSessionAsync(database, sellerId, new DateOnly(2026, 11, 4), AtUtc, "Closed", 0);
        var secondId = await CreateSessionAsync(
            database,
            sellerId,
            new DateOnly(2026, 11, 5),
            AtUtc.AddHours(1),
            "Closed",
            0);
        await CreateSessionAsync(
            database,
            otherSellerId,
            new DateOnly(2026, 11, 5),
            AtUtc.AddHours(2),
            "Closed",
            0);
        await using var context = database.CreateContext();
        var store = new EfCashSessionHistoryStore(context);

        var page = await store.GetHistoryAsync(
            new CashSessionHistoryQuery(
                new DateOnly(2026, 11, 5),
                new DateOnly(2026, 11, 5),
                sellerId,
                0,
                1),
            TestContext.Current.CancellationToken);

        page.TotalCount.ShouldBe(1);
        page.Items.Select(item => item.SessionId).ShouldBe([secondId]);
    }

    private static async Task<(long OwnerId, long SellerId)> CreateUsersAsync(SqliteTestDatabase database)
    {
        await using var context = database.CreateContext();
        var owner = User.Create(
            "owner",
            "Propriétaire",
            Role.Owner,
            new PasswordHash("hash", "salt", 600_000),
            AtUtc).Value;
        var seller = User.Create(
            "seller",
            "Vendeur",
            Role.Seller,
            new PasswordHash("hash", "salt", 600_000),
            AtUtc).Value;
        context.Users.AddRange(owner, seller);
        await context.SaveChangesAsync(TestContext.Current.CancellationToken);
        return (owner.Id, seller.Id);
    }

    private static async Task<long> CreateSellerAsync(
        SqliteTestDatabase database,
        string username,
        string displayName)
    {
        await using var context = database.CreateContext();
        var seller = User.Create(
            username,
            displayName,
            Role.Seller,
            new PasswordHash("hash", "salt", 600_000),
            AtUtc).Value;
        context.Users.Add(seller);
        await context.SaveChangesAsync(TestContext.Current.CancellationToken);
        return seller.Id;
    }

    private static async Task<long> CreateSessionAsync(
        SqliteTestDatabase database,
        long openedByUserId,
        DateOnly businessDate,
        DateTime openedAtUtc,
        string status,
        long? varianceAr)
    {
        await using var context = database.CreateContext();
        var session = new CashSessionRecord
        {
            BusinessDate = businessDate,
            OpenedByUserId = openedByUserId,
            OpenedAtUtc = openedAtUtc,
            OpeningFloatAr = 20_000,
            ClosedAtUtc = status == "Closed" ? openedAtUtc.AddHours(8) : null,
            CashCountedAr = varianceAr is null ? null : 19_000 + varianceAr,
            CashExpectedAr = varianceAr is null ? null : 19_000,
            VarianceAr = varianceAr,
            VarianceReason = varianceAr is null or 0 ? null : "Écart de caisse",
            FloatLeftAr = varianceAr is null ? null : 10_000,
            RemittanceAr = varianceAr is null ? null : 9_000 + varianceAr,
            Status = status
        };
        context.CashSessions.Add(session);
        await context.SaveChangesAsync(TestContext.Current.CancellationToken);
        return session.Id;
    }

    private static async Task AddRemittanceAsync(
        SqliteTestDatabase database,
        long cashSessionId,
        long createdByUserId,
        long ownerId,
        long amountAr,
        DateTime? confirmedAtUtc)
    {
        await using var context = database.CreateContext();
        var remittance = new CashRemittanceRecord
        {
            CashSessionId = cashSessionId,
            AmountAr = amountAr,
            CreatedByUserId = createdByUserId,
            CreatedAtUtc = AtUtc
        };
        if (confirmedAtUtc is not null)
        {
            remittance.ConfirmedByUserId = ownerId;
            remittance.ConfirmedAtUtc = confirmedAtUtc;
        }

        context.CashRemittances.Add(remittance);
        await context.SaveChangesAsync(TestContext.Current.CancellationToken);
    }
}
