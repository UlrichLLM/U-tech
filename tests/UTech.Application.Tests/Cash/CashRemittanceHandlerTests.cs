using Shouldly;
using UTech.Application.Abstractions;
using UTech.Application.Authorization;
using UTech.Application.Features.Cash;
using UTech.Domain.Identity;

namespace UTech.Application.Tests.Cash;

public sealed class CashRemittanceHandlerTests
{
    private static readonly DateTime AtUtc = new(2026, 11, 5, 8, 0, 0, DateTimeKind.Utc);

    [Fact]
    public async Task GetPending_SellerIsRefusedBeforeStoreRead()
    {
        var store = new TestCashRemittanceStore();
        var handler = CreateHandler(store, Role.Seller);

        var result = await handler.GetPendingAsync(CancellationToken.None);

        result.IsSuccess.ShouldBeFalse();
        result.Error.Code.ShouldBe("Auth.Forbidden");
        store.ReadCount.ShouldBe(0);
    }

    [Fact]
    public async Task ConfirmReceived_SellerIsRefusedBeforeStoreWrite()
    {
        var store = new TestCashRemittanceStore();
        var handler = CreateHandler(store, Role.Seller);

        var result = await handler.ConfirmReceivedAsync(7, CancellationToken.None);

        result.IsSuccess.ShouldBeFalse();
        result.Error.Code.ShouldBe("Auth.Forbidden");
        store.ConfirmationCount.ShouldBe(0);
    }

    [Fact]
    public async Task GetPending_OwnerReceivesOnlyTheStorePendingItems()
    {
        var store = new TestCashRemittanceStore();
        var handler = CreateHandler(store, Role.Owner);

        var result = await handler.GetPendingAsync(CancellationToken.None);

        result.IsSuccess.ShouldBeTrue();
        result.Value.ShouldBe(store.Pending);
        store.ReadCount.ShouldBe(1);
    }

    [Fact]
    public async Task ConfirmReceived_OwnerPassesIdentityAndUtcTimeToStore()
    {
        var store = new TestCashRemittanceStore();
        var handler = CreateHandler(store, Role.Owner);

        var result = await handler.ConfirmReceivedAsync(7, CancellationToken.None);

        result.IsSuccess.ShouldBeTrue();
        store.LastRemittanceId.ShouldBe(7);
        store.LastOwnerId.ShouldBe(42);
        store.LastConfirmedAtUtc.ShouldBe(AtUtc);
    }

    [Fact]
    public async Task ConfirmReceived_RejectsInvalidIdBeforeStoreWrite()
    {
        var store = new TestCashRemittanceStore();
        var handler = CreateHandler(store, Role.Owner);

        var result = await handler.ConfirmReceivedAsync(0, CancellationToken.None);

        result.IsSuccess.ShouldBeFalse();
        result.Error.Code.ShouldBe("Cash.Remittance.InvalidId");
        store.ConfirmationCount.ShouldBe(0);
    }

    [Theory]
    [InlineData(CashRemittanceConfirmationOutcome.NotFound, "Cash.Remittance.NotFound")]
    [InlineData(CashRemittanceConfirmationOutcome.AlreadyConfirmed, "Cash.Remittance.AlreadyConfirmed")]
    public async Task ConfirmReceived_MapsStoreOutcome(
        CashRemittanceConfirmationOutcome outcome,
        string expectedErrorCode)
    {
        var store = new TestCashRemittanceStore { ConfirmationOutcome = outcome };
        var handler = CreateHandler(store, Role.Owner);

        var result = await handler.ConfirmReceivedAsync(7, CancellationToken.None);

        result.IsSuccess.ShouldBeFalse();
        result.Error.Code.ShouldBe(expectedErrorCode);
    }

    private static CashRemittanceHandler CreateHandler(
        TestCashRemittanceStore store,
        Role role)
    {
        var user = new TestCurrentUser(role);
        return new CashRemittanceHandler(
            store,
            new AuthorizationService(user),
            user,
            new FixedClock());
    }

    private sealed class TestCurrentUser(Role role) : ICurrentUser
    {
        public long Id => 42;

        public Role Role { get; } = role;

        public bool MustChangePassword => false;
    }

    private sealed class FixedClock : IBusinessClock
    {
        public DateTime UtcNow => AtUtc;

        public DateOnly Today => new(2026, 11, 5);

        public DateOnly ToBusinessDate(DateTime utc) => DateOnly.FromDateTime(utc);
    }

    private sealed class TestCashRemittanceStore : ICashRemittanceStore
    {
        public IReadOnlyList<PendingCashRemittance> Pending { get; } =
            [new(7, 3, new DateOnly(2026, 11, 4), 91_000)];

        public CashRemittanceConfirmationOutcome ConfirmationOutcome { get; set; } =
            CashRemittanceConfirmationOutcome.Succeeded;

        public int ReadCount { get; private set; }

        public int ConfirmationCount { get; private set; }

        public long LastRemittanceId { get; private set; }

        public long LastOwnerId { get; private set; }

        public DateTime LastConfirmedAtUtc { get; private set; }

        public Task<IReadOnlyList<PendingCashRemittance>> GetPendingAsync(
            CancellationToken cancellationToken)
        {
            ReadCount++;
            return Task.FromResult(Pending);
        }

        public Task<CashRemittanceConfirmationOutcome> ConfirmReceivedAsync(
            long remittanceId,
            long ownerId,
            DateTime confirmedAtUtc,
            CancellationToken cancellationToken)
        {
            ConfirmationCount++;
            LastRemittanceId = remittanceId;
            LastOwnerId = ownerId;
            LastConfirmedAtUtc = confirmedAtUtc;
            return Task.FromResult(ConfirmationOutcome);
        }
    }
}
