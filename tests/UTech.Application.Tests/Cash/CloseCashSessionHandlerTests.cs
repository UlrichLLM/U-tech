using Shouldly;
using UTech.Application.Abstractions;
using UTech.Application.Authorization;
using UTech.Application.Features.Cash;
using UTech.Domain.Cash;
using UTech.Domain.Identity;

namespace UTech.Application.Tests.Cash;

public sealed class CloseCashSessionHandlerTests
{
    [Fact]
    public async Task GetSnapshot_UnauthenticatedUserIsRefusedBeforeStoreRead()
    {
        var user = new TestCurrentUser(Role.Seller, 0);
        var store = new TestCashSessionStore();
        var handler = new CloseCashSessionHandler(
            store, new TestCashSessionBackup(), new AuthorizationService(user), user, new FixedClock());

        var result = await handler.GetSnapshotAsync(CancellationToken.None);

        result.IsSuccess.ShouldBeFalse();
        result.Error.Code.ShouldBe("Auth.Forbidden");
        store.SnapshotReadCount.ShouldBe(0);
    }

    [Fact]
    public async Task Execute_MapsStoreVarianceReasonFailure()
    {
        var user = new TestCurrentUser(Role.Owner);
        var store = new TestCashSessionStore
        {
            CloseOutcome = CashSessionCloseOutcome.VarianceReasonRequired
        };
        var handler = new CloseCashSessionHandler(
            store, new TestCashSessionBackup(), new AuthorizationService(user), user, new FixedClock());

        var result = await handler.ExecuteAsync(
            new CloseCashSessionCommand(
                [new CashDenominationCount(1_000, 1)],
                500,
                string.Empty),
            CancellationToken.None);

        result.IsSuccess.ShouldBeFalse();
        result.Error.Code.ShouldBe("Cash.Session.VarianceReasonRequired");
        store.CountedCashAr.ShouldBe(1_000);
        store.FloatLeftAr.ShouldBe(500);
        store.ActorUserId.ShouldBe(user.Id);
        store.ClosedAtUtc.ShouldBe(new DateTime(2026, 11, 5, 8, 0, 0, DateTimeKind.Utc));
    }

    [Fact]
    public async Task Execute_RejectsUnsupportedDenominationBeforeStoreWrite()
    {
        var user = new TestCurrentUser(Role.Seller);
        var store = new TestCashSessionStore();
        var handler = new CloseCashSessionHandler(
            store, new TestCashSessionBackup(), new AuthorizationService(user), user, new FixedClock());

        var result = await handler.ExecuteAsync(
            new CloseCashSessionCommand(
                [new CashDenominationCount(50, 20)],
                0,
                string.Empty),
            CancellationToken.None);

        result.IsSuccess.ShouldBeFalse();
        result.Error.Code.ShouldBe("Cash.Session.InvalidDenominationCount");
        store.CloseCount.ShouldBe(0);
    }

    [Fact]
    public async Task Execute_CreatesBackupAfterSuccessfulClosure()
    {
        var user = new TestCurrentUser(Role.Seller);
        var store = new TestCashSessionStore
        {
            CloseOutcome = CashSessionCloseOutcome.Succeeded,
            CloseSummary = new CashDueSummary(1_000, new Dictionary<string, long>(), 0, 0,
                1_000, 1_000, 0, 0, 1_000,
                CashSessionId: 7,
                BusinessDate: new DateOnly(2026, 11, 5),
                SellerDisplayName: "Vendeur",
                TicketNumbers: ["T-2026-000001"])
        };
        var backup = new TestCashSessionBackup();
        var handler = new CloseCashSessionHandler(
            store, backup, new AuthorizationService(user), user, new FixedClock());

        var result = await handler.ExecuteAsync(
            new CloseCashSessionCommand(
                [new CashDenominationCount(1_000, 1)],
                0,
                string.Empty),
            CancellationToken.None);

        result.IsSuccess.ShouldBeTrue();
        result.Value.Summary.RemittanceAr.ShouldBe(1_000);
        result.Value.RemittanceSlip.CashSessionId.ShouldBe(7);
        result.Value.RemittanceSlip.TicketNumbers.ShouldBe(["T-2026-000001"]);
        result.Value.BackupError.ShouldBeNull();
        backup.CreateCount.ShouldBe(1);
    }

    [Fact]
    public async Task Execute_ReportsBackupFailureWithoutHidingCommittedClosure()
    {
        var user = new TestCurrentUser(Role.Seller);
        var store = new TestCashSessionStore
        {
            CloseOutcome = CashSessionCloseOutcome.Succeeded,
            CloseSummary = new CashDueSummary(1_000, new Dictionary<string, long>(), 0, 0,
                1_000, 1_000, 0, 0, 1_000,
                CashSessionId: 7,
                BusinessDate: new DateOnly(2026, 11, 5),
                SellerDisplayName: "Vendeur")
        };
        var backup = new TestCashSessionBackup { ShouldFail = true };
        var handler = new CloseCashSessionHandler(
            store, backup, new AuthorizationService(user), user, new FixedClock());

        var result = await handler.ExecuteAsync(
            new CloseCashSessionCommand(
                [new CashDenominationCount(1_000, 1)],
                0,
                string.Empty),
            CancellationToken.None);

        result.IsSuccess.ShouldBeTrue();
        store.CloseCount.ShouldBe(1);
        result.Value.BackupError?.Code.ShouldBe("Cash.Session.BackupFailed");
    }

    private sealed class TestCurrentUser(Role role, long id = 42) : ICurrentUser
    {
        public long Id { get; } = id;

        public Role Role { get; } = role;

        public bool MustChangePassword => false;
    }

    private sealed class FixedClock : IBusinessClock
    {
        public DateTime UtcNow => new(2026, 11, 5, 8, 0, 0, DateTimeKind.Utc);

        public DateOnly Today => new(2026, 11, 5);

        public DateOnly ToBusinessDate(DateTime utc) => DateOnly.FromDateTime(utc);
    }

    private sealed class TestCashSessionStore : ICashSessionStore
    {
        public CashSessionCloseOutcome CloseOutcome { get; init; } =
            CashSessionCloseOutcome.Succeeded;

        public CashDueSummary? CloseSummary { get; init; }

        public int SnapshotReadCount { get; private set; }

        public int CloseCount { get; private set; }

        public long CountedCashAr { get; private set; }

        public long FloatLeftAr { get; private set; }

        public long ActorUserId { get; private set; }

        public DateTime ClosedAtUtc { get; private set; }

        public Task<CashSessionStatus> GetSessionStatusAsync(
            DateOnly businessDate,
            CancellationToken cancellationToken) =>
            Task.FromResult(new CashSessionStatus(null, false, false));

        public Task<CashJournalSummary?> GetCurrentJournalAsync(
            DateOnly businessDate,
            CancellationToken cancellationToken) =>
            Task.FromResult<CashJournalSummary?>(null);

        public Task<CashSessionOpenOutcome> OpenAsync(
            long openingFloatAr,
            long actorUserId,
            DateTime openedAtUtc,
            DateOnly businessDate,
            CancellationToken cancellationToken) =>
            Task.FromResult(CashSessionOpenOutcome.Succeeded);

        public Task<CashSessionCloseSnapshot?> GetCloseSnapshotAsync(
            CancellationToken cancellationToken)
        {
            SnapshotReadCount++;
            return Task.FromResult<CashSessionCloseSnapshot?>(null);
        }

        public Task<(CashSessionCloseOutcome Outcome, CashDueSummary? Summary)> CloseAsync(
            long countedCashAr,
            long floatLeftAr,
            string varianceReason,
            long actorUserId,
            DateTime closedAtUtc,
            CancellationToken cancellationToken)
        {
            CloseCount++;
            CountedCashAr = countedCashAr;
            FloatLeftAr = floatLeftAr;
            ActorUserId = actorUserId;
            ClosedAtUtc = closedAtUtc;
            return Task.FromResult<(CashSessionCloseOutcome, CashDueSummary?)>(
                (CloseOutcome, CloseSummary));
        }

        public Task<CashMovementRecordOutcome> RecordMovementAsync(
            CashMovementType type,
            long amountAr,
            string reason,
            long actorUserId,
            DateTime createdAtUtc,
            CancellationToken cancellationToken) =>
            Task.FromResult(CashMovementRecordOutcome.Succeeded);
    }

    private sealed class TestCashSessionBackup : ICashSessionBackup
    {
        public int CreateCount { get; private set; }

        public bool ShouldFail { get; init; }

        public Task<UTech.Domain.Common.Result<string>> CreateAfterCloseAsync(
            CancellationToken cancellationToken)
        {
            CreateCount++;
            return Task.FromResult(ShouldFail
                ? UTech.Domain.Common.Result<string>.Failure(new UTech.Domain.Common.Error(
                    "Cash.Session.BackupFailed",
                    "La clôture est enregistrée, mais la sauvegarde automatique a échoué."))
                : UTech.Domain.Common.Result<string>.Success("backup.db"));
        }
    }
}
