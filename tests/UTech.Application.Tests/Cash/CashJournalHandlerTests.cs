using Shouldly;
using UTech.Application.Abstractions;
using UTech.Application.Authorization;
using UTech.Application.Features.Cash;
using UTech.Domain.Cash;
using UTech.Domain.Identity;

namespace UTech.Application.Tests.Cash;

public sealed class CashJournalHandlerTests
{
    [Fact]
    public async Task GetCurrent_SellerCanReadOnlyCurrentDateJournal()
    {
        var date = new DateOnly(2026, 11, 5);
        var user = new TestCurrentUser(Role.Seller);
        var store = new TestCashSessionStore();
        var handler = new CashJournalHandler(store, new AuthorizationService(user), new FixedClock(date));

        var result = await handler.GetCurrentAsync(CancellationToken.None);

        result.IsSuccess.ShouldBeTrue();
        result.Value.ShouldBe(store.Journal);
        store.RequestedDate.ShouldBe(date);
        store.ReadCount.ShouldBe(1);
    }

    [Fact]
    public async Task GetCurrent_UnauthenticatedUserIsRefusedBeforeStoreRead()
    {
        var store = new TestCashSessionStore();
        var user = new TestCurrentUser(Role.Seller, 0);
        var handler = new CashJournalHandler(
            store, new AuthorizationService(user), new FixedClock(new DateOnly(2026, 11, 5)));

        var result = await handler.GetCurrentAsync(CancellationToken.None);

        result.IsSuccess.ShouldBeFalse();
        result.Error.Code.ShouldBe("Auth.Forbidden");
        store.ReadCount.ShouldBe(0);
    }

    private sealed class TestCurrentUser(Role role, long id = 42) : ICurrentUser
    {
        public long Id { get; } = id;

        public Role Role { get; } = role;

        public bool MustChangePassword => false;
    }

    private sealed class FixedClock(DateOnly date) : IBusinessClock
    {
        public DateTime UtcNow => new(2026, 11, 5, 8, 0, 0, DateTimeKind.Utc);

        public DateOnly Today { get; } = date;

        public DateOnly ToBusinessDate(DateTime utc) => DateOnly.FromDateTime(utc);
    }

    private sealed class TestCashSessionStore : ICashSessionStore
    {
        public CashJournalSummary Journal { get; } =
            new([], 0, 0, new Dictionary<string, long>(), 0, 0, 0, 0, 0, 0);

        public DateOnly? RequestedDate { get; private set; }

        public int ReadCount { get; private set; }

        public Task<CashJournalSummary?> GetCurrentJournalAsync(
            DateOnly businessDate,
            CancellationToken cancellationToken)
        {
            RequestedDate = businessDate;
            ReadCount++;
            return Task.FromResult<CashJournalSummary?>(Journal);
        }

        public Task<CashSessionStatus> GetSessionStatusAsync(
            DateOnly businessDate,
            CancellationToken cancellationToken) =>
            Task.FromResult(new CashSessionStatus(null, false, false));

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
                (CashSessionCloseOutcome.NoOpenSession, null));

        public Task<CashMovementRecordOutcome> RecordMovementAsync(
            CashMovementType type,
            long amountAr,
            string reason,
            long actorUserId,
            DateTime createdAtUtc,
            CancellationToken cancellationToken) =>
            Task.FromResult(CashMovementRecordOutcome.Succeeded);
    }
}
