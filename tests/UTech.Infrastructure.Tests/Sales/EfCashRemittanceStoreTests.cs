using Microsoft.EntityFrameworkCore;
using Shouldly;
using UTech.Application.Features.Cash;
using UTech.Domain.Identity;
using UTech.Infrastructure.Persistence;
using UTech.Infrastructure.Persistence.Entities;
using UTech.Infrastructure.Tests.Support;

namespace UTech.Infrastructure.Tests.Sales;

public sealed class EfCashRemittanceStoreTests
{
    private static readonly DateTime AtUtc = new(2026, 11, 5, 8, 0, 0, DateTimeKind.Utc);
    private static readonly DateOnly BusinessDate = new(2026, 11, 4);

    [Fact]
    public async Task GetPending_ReturnsOnlyUnconfirmedRemittancesInStableOrder()
    {
        await using var database = new SqliteTestDatabase();
        await database.InitializeAsync();
        var ownerId = await CreateOwnerAsync(database);
        await CreateClosedSessionWithRemittanceAsync(database, ownerId, 20_000, null);
        await CreateClosedSessionWithRemittanceAsync(database, ownerId, 30_000, AtUtc);
        await CreateClosedSessionWithRemittanceAsync(database, ownerId, 10_000, null);
        await using var context = database.CreateContext();
        var store = new EfCashRemittanceStore(context);

        var pending = await store.GetPendingAsync(TestContext.Current.CancellationToken);

        pending.Select(item => item.AmountAr).ShouldBe([20_000, 10_000]);
        pending.Select(item => item.BusinessDate).ShouldAllBe(date => date == BusinessDate);
    }

    [Fact]
    public async Task ConfirmReceived_PersistsConfirmationAndAuditAtomically()
    {
        await using var database = new SqliteTestDatabase();
        await database.InitializeAsync();
        var ownerId = await CreateOwnerAsync(database);
        var remittanceId = await CreateClosedSessionWithRemittanceAsync(database, ownerId, 91_000, null);
        await using var context = database.CreateContext();
        var store = new EfCashRemittanceStore(context);

        var outcome = await store.ConfirmReceivedAsync(
            remittanceId,
            ownerId,
            AtUtc,
            TestContext.Current.CancellationToken);

        outcome.ShouldBe(CashRemittanceConfirmationOutcome.Succeeded);
        var remittance = await context.CashRemittances.SingleAsync(
            item => item.Id == remittanceId,
            TestContext.Current.CancellationToken);
        remittance.ConfirmedByUserId.ShouldBe(ownerId);
        remittance.ConfirmedAtUtc.ShouldBe(AtUtc);
        var audit = await context.AuditLogs.SingleAsync(
            item => item.Action == "CashRemittanceConfirmed",
            TestContext.Current.CancellationToken);
        audit.UserId.ShouldBe(ownerId);
        audit.EntityId.ShouldBe(remittanceId);
    }

    [Fact]
    public async Task ConfirmReceived_AlreadyConfirmedDoesNotAddAnotherAudit()
    {
        await using var database = new SqliteTestDatabase();
        await database.InitializeAsync();
        var ownerId = await CreateOwnerAsync(database);
        var remittanceId = await CreateClosedSessionWithRemittanceAsync(database, ownerId, 91_000, AtUtc);
        await using var context = database.CreateContext();
        var store = new EfCashRemittanceStore(context);

        var outcome = await store.ConfirmReceivedAsync(
            remittanceId,
            ownerId,
            AtUtc.AddMinutes(1),
            TestContext.Current.CancellationToken);

        outcome.ShouldBe(CashRemittanceConfirmationOutcome.AlreadyConfirmed);
        (await context.AuditLogs.CountAsync(
            item => item.Action == "CashRemittanceConfirmed",
            TestContext.Current.CancellationToken)).ShouldBe(0);
    }

    [Fact]
    public async Task ConfirmReceived_UnknownRemittanceReturnsNotFound()
    {
        await using var database = new SqliteTestDatabase();
        await database.InitializeAsync();
        var ownerId = await CreateOwnerAsync(database);
        await using var context = database.CreateContext();

        var outcome = await new EfCashRemittanceStore(context).ConfirmReceivedAsync(
            999,
            ownerId,
            AtUtc,
            TestContext.Current.CancellationToken);

        outcome.ShouldBe(CashRemittanceConfirmationOutcome.NotFound);
    }

    [Fact]
    public async Task ConfirmReceived_AuditFailureRollsBackConfirmation()
    {
        await using var database = new SqliteTestDatabase();
        await database.InitializeAsync();
        var ownerId = await CreateOwnerAsync(database);
        var remittanceId = await CreateClosedSessionWithRemittanceAsync(database, ownerId, 91_000, null);
        await using (var context = database.CreateContext())
        {
            await context.Database.ExecuteSqlRawAsync(
                "CREATE TRIGGER FailRemittanceAudit BEFORE INSERT ON AuditLogs " +
                "WHEN NEW.Action = 'CashRemittanceConfirmed' BEGIN SELECT RAISE(ABORT, 'injected'); END",
                TestContext.Current.CancellationToken);
        }

        await using (var context = database.CreateContext())
        {
            var store = new EfCashRemittanceStore(context);
            await Should.ThrowAsync<DbUpdateException>(() => store.ConfirmReceivedAsync(
                remittanceId,
                ownerId,
                AtUtc,
                TestContext.Current.CancellationToken));
        }

        await using var verificationContext = database.CreateContext();
        var remittance = await verificationContext.CashRemittances.SingleAsync(
            item => item.Id == remittanceId,
            TestContext.Current.CancellationToken);
        remittance.ConfirmedAtUtc.ShouldBeNull();
        remittance.ConfirmedByUserId.ShouldBeNull();
        (await verificationContext.AuditLogs.CountAsync(
            item => item.Action == "CashRemittanceConfirmed",
            TestContext.Current.CancellationToken)).ShouldBe(0);
    }

    [Fact]
    public async Task Migration_AddsConfirmationColumnsWithoutChangingExistingRemittances()
    {
        await using var database = new SqliteTestDatabase("20261105163146_PersistCashRemittance");
        await database.InitializeAsync();
        var ownerId = await database.InsertLegacyUserAsync(
            "owner",
            "Propriétaire",
            AtUtc,
            TestContext.Current.CancellationToken);
        await using (var context = database.CreateContext())
        {
            var session = new CashSessionRecord
            {
                BusinessDate = BusinessDate,
                OpenedByUserId = ownerId,
                OpenedAtUtc = AtUtc.AddHours(-8),
                OpeningFloatAr = 20_000,
                ClosedAtUtc = AtUtc,
                CashCountedAr = 111_000,
                CashExpectedAr = 111_000,
                VarianceAr = 0,
                FloatLeftAr = 20_000,
                RemittanceAr = 91_000,
                Status = "Closed"
            };
            context.CashSessions.Add(session);
            await context.SaveChangesAsync(TestContext.Current.CancellationToken);
            await context.Database.ExecuteSqlInterpolatedAsync(
                $"INSERT INTO CashRemittances (CashSessionId, AmountAr, CreatedByUserId, CreatedAtUtc) VALUES ({session.Id}, {91_000}, {ownerId}, {AtUtc})",
                TestContext.Current.CancellationToken);
            await context.Database.MigrateAsync(TestContext.Current.CancellationToken);
        }

        await using var upgradedContext = database.CreateContext();
        var remittance = await upgradedContext.CashRemittances.SingleAsync(
            TestContext.Current.CancellationToken);
        remittance.AmountAr.ShouldBe(91_000);
        remittance.ConfirmedAtUtc.ShouldBeNull();
        remittance.ConfirmedByUserId.ShouldBeNull();
    }

    private static async Task<long> CreateOwnerAsync(SqliteTestDatabase database)
    {
        await using var context = database.CreateContext();
        var owner = User.Create(
            "owner",
            "Propriétaire",
            Role.Owner,
            new PasswordHash("hash", "salt", 600_000),
            AtUtc).Value;
        context.Users.Add(owner);
        await context.SaveChangesAsync(TestContext.Current.CancellationToken);
        return owner.Id;
    }

    private static async Task<long> CreateClosedSessionWithRemittanceAsync(
        SqliteTestDatabase database,
        long ownerId,
        long amountAr,
        DateTime? confirmedAtUtc)
    {
        await using var context = database.CreateContext();
        var session = new CashSessionRecord
        {
            BusinessDate = BusinessDate,
            OpenedByUserId = ownerId,
            OpenedAtUtc = AtUtc.AddHours(-8),
            OpeningFloatAr = 20_000,
            ClosedAtUtc = AtUtc,
            CashCountedAr = amountAr + 20_000,
            CashExpectedAr = amountAr + 20_000,
            VarianceAr = 0,
            FloatLeftAr = 20_000,
            RemittanceAr = amountAr,
            Status = "Closed"
        };
        context.CashSessions.Add(session);
        await context.SaveChangesAsync(TestContext.Current.CancellationToken);
        var remittance = new CashRemittanceRecord
        {
            CashSessionId = session.Id,
            AmountAr = amountAr,
            CreatedByUserId = ownerId,
            CreatedAtUtc = AtUtc
        };
        if (confirmedAtUtc is not null)
        {
            remittance.ConfirmedByUserId = ownerId;
            remittance.ConfirmedAtUtc = confirmedAtUtc;
        }

        context.CashRemittances.Add(remittance);
        await context.SaveChangesAsync(TestContext.Current.CancellationToken);
        return remittance.Id;
    }
}
