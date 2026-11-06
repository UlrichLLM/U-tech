using Shouldly;
using UTech.Application.Abstractions;
using UTech.Application.Authorization;
using UTech.Application.Features.Cash;
using UTech.Domain.Cash;
using UTech.Domain.Identity;

namespace UTech.Application.Tests.Cash;

public sealed class RecordCashMovementHandlerTests
{
    [Theory]
    [InlineData(CashMovementType.Expense)]
    [InlineData(CashMovementType.Withdrawal)]
    [InlineData(CashMovementType.Deposit)]
    public async Task Execute_SellerCanRecordReasonedMovementInOpenSession(CashMovementType type)
    {
        var currentUser = new TestCurrentUser(Role.Seller);
        var store = new TestCashSessionStore();
        var handler = new RecordCashMovementHandler(
            store,
            new AuthorizationService(currentUser),
            currentUser,
            new FixedClock());

        var result = await handler.ExecuteAsync(
            new RecordCashMovementCommand(type, 5_000, "Achat fournitures"),
            CancellationToken.None);

        result.IsSuccess.ShouldBeTrue();
        store.Type.ShouldBe(type);
        store.AmountAr.ShouldBe(5_000);
        store.Reason.ShouldBe("Achat fournitures");
        store.ActorUserId.ShouldBe(currentUser.Id);
        store.CreatedAtUtc.ShouldBe(new DateTime(2026, 11, 5, 8, 0, 0, DateTimeKind.Utc));
        store.WriteCount.ShouldBe(1);
    }

    [Theory]
    [InlineData(0, "Motif valable")]
    [InlineData(-1, "Motif valable")]
    [InlineData(1, "non")]
    [InlineData(1, "")]
    public async Task Execute_InvalidAmountOrReasonIsRejectedBeforeStore(long amountAr, string reason)
    {
        var currentUser = new TestCurrentUser(Role.Seller);
        var store = new TestCashSessionStore();
        var handler = new RecordCashMovementHandler(
            store,
            new AuthorizationService(currentUser),
            currentUser,
            new FixedClock());

        var result = await handler.ExecuteAsync(
            new RecordCashMovementCommand(CashMovementType.Expense, amountAr, reason),
            CancellationToken.None);

        result.IsSuccess.ShouldBeFalse();
        result.Error.Code.ShouldBe("Cash.Movement.Invalid");
        store.WriteCount.ShouldBe(0);
    }

    [Fact]
    public async Task Execute_NoOpenSessionReturnsBusinessError()
    {
        var currentUser = new TestCurrentUser(Role.Seller);
        var store = new TestCashSessionStore
        {
            RecordOutcome = CashMovementRecordOutcome.NoOpenSession
        };
        var handler = new RecordCashMovementHandler(
            store,
            new AuthorizationService(currentUser),
            currentUser,
            new FixedClock());

        var result = await handler.ExecuteAsync(
            new RecordCashMovementCommand(CashMovementType.Deposit, 5_000, "Apport caisse"),
            CancellationToken.None);

        result.IsSuccess.ShouldBeFalse();
        result.Error.Code.ShouldBe("Cash.Movement.NoOpenSession");
    }

    [Fact]
    public async Task Execute_UnauthenticatedUserIsRefusedBeforeStoreWrite()
    {
        var currentUser = new TestCurrentUser(Role.Seller, 0);
        var store = new TestCashSessionStore();
        var handler = new RecordCashMovementHandler(
            store,
            new AuthorizationService(currentUser),
            currentUser,
            new FixedClock());

        var result = await handler.ExecuteAsync(
            new RecordCashMovementCommand(CashMovementType.Deposit, 5_000, "Apport caisse"),
            CancellationToken.None);

        result.IsSuccess.ShouldBeFalse();
        result.Error.Code.ShouldBe("Auth.Forbidden");
        store.WriteCount.ShouldBe(0);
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
        public CashMovementType Type { get; private set; }

        public long AmountAr { get; private set; }

        public string Reason { get; private set; } = string.Empty;

        public long ActorUserId { get; private set; }

        public DateTime CreatedAtUtc { get; private set; }

        public int WriteCount { get; private set; }

        public CashMovementRecordOutcome RecordOutcome { get; init; } =
            CashMovementRecordOutcome.Succeeded;

        public Task<CashMovementRecordOutcome> RecordMovementAsync(
            CashMovementType type,
            long amountAr,
            string reason,
            long actorUserId,
            DateTime createdAtUtc,
            CancellationToken cancellationToken)
        {
            Type = type;
            AmountAr = amountAr;
            Reason = reason;
            ActorUserId = actorUserId;
            CreatedAtUtc = createdAtUtc;
            WriteCount++;
            return Task.FromResult(RecordOutcome);
        }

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
            CancellationToken cancellationToken) =>
            Task.FromResult<CashSessionCloseSnapshot?>(null);

        public Task<(CashSessionCloseOutcome Outcome, CashDueSummary? Summary)> CloseAsync(
            long countedCashAr,
            long floatLeftAr,
            string varianceReason,
            long actorUserId,
            DateTime closedAtUtc,
            CancellationToken cancellationToken) =>
            Task.FromResult<(CashSessionCloseOutcome, CashDueSummary?)>(
                (CashSessionCloseOutcome.Succeeded, null));
    }
}
