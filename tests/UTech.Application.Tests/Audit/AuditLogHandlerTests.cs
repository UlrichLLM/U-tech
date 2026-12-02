using Shouldly;
using UTech.Application.Abstractions;
using UTech.Application.Authorization;
using UTech.Application.Features.Audit;
using UTech.Domain.Identity;

namespace UTech.Application.Tests.Audit;

public sealed class AuditLogHandlerTests
{
    [Fact]
    public async Task List_SellerIsRefusedBeforeStoreRead()
    {
        var store = new TestAuditLogStore();
        var handler = CreateHandler(store, Role.Seller);

        var result = await handler.ListAsync(
            new AuditLogQuery(null, null, null, null, 0, 25),
            CancellationToken.None);

        result.IsSuccess.ShouldBeFalse();
        result.Error.Code.ShouldBe("Auth.Forbidden");
        store.ReadCount.ShouldBe(0);
    }

    [Fact]
    public async Task List_OwnerReceivesTheFilteredPage()
    {
        var store = new TestAuditLogStore();
        var handler = CreateHandler(store, Role.Owner);
        var query = new AuditLogQuery(
            new DateOnly(2026, 11, 1),
            new DateOnly(2026, 11, 5),
            7,
            "Sale",
            1,
            25);

        var result = await handler.ListAsync(query, CancellationToken.None);

        result.IsSuccess.ShouldBeTrue();
        result.Value.ShouldBe(store.Page);
        store.ReadCount.ShouldBe(1);
        store.LastQuery.ShouldBe(query);
    }

    [Fact]
    public async Task List_TrimsTheActionFilter()
    {
        var store = new TestAuditLogStore();
        var handler = CreateHandler(store, Role.Owner);

        var result = await handler.ListAsync(
            new AuditLogQuery(null, null, null, "  Sale  ", 0, 25),
            CancellationToken.None);

        result.IsSuccess.ShouldBeTrue();
        store.LastQuery.ShouldNotBeNull();
        store.LastQuery!.Action.ShouldBe("Sale");
    }

    [Fact]
    public async Task List_BlankActionFilterBecomesNull()
    {
        var store = new TestAuditLogStore();
        var handler = CreateHandler(store, Role.Owner);

        var result = await handler.ListAsync(
            new AuditLogQuery(null, null, null, "   ", 0, 25),
            CancellationToken.None);

        result.IsSuccess.ShouldBeTrue();
        store.LastQuery.ShouldNotBeNull();
        store.LastQuery!.Action.ShouldBeNull();
    }

    [Theory]
    [InlineData(-1, 25)]
    [InlineData(0, 0)]
    [InlineData(0, 101)]
    public async Task List_InvalidPageIsRejectedBeforeStoreRead(int pageIndex, int pageSize)
    {
        var store = new TestAuditLogStore();
        var handler = CreateHandler(store, Role.Owner);

        var result = await handler.ListAsync(
            new AuditLogQuery(null, null, null, null, pageIndex, pageSize),
            CancellationToken.None);

        result.IsSuccess.ShouldBeFalse();
        result.Error.Code.ShouldBe("Audit.InvalidQuery");
        store.ReadCount.ShouldBe(0);
    }

    [Fact]
    public async Task List_ReversedDateRangeIsRejectedBeforeStoreRead()
    {
        var store = new TestAuditLogStore();
        var handler = CreateHandler(store, Role.Owner);

        var result = await handler.ListAsync(
            new AuditLogQuery(
                new DateOnly(2026, 11, 5),
                new DateOnly(2026, 11, 1),
                null,
                null,
                0,
                25),
            CancellationToken.None);

        result.IsSuccess.ShouldBeFalse();
        result.Error.Code.ShouldBe("Audit.InvalidQuery");
        store.ReadCount.ShouldBe(0);
    }

    [Fact]
    public async Task List_TooLongActionFilterIsRejectedBeforeStoreRead()
    {
        var store = new TestAuditLogStore();
        var handler = CreateHandler(store, Role.Owner);

        var result = await handler.ListAsync(
            new AuditLogQuery(null, null, null, new string('a', 81), 0, 25),
            CancellationToken.None);

        result.IsSuccess.ShouldBeFalse();
        result.Error.Code.ShouldBe("Audit.InvalidQuery");
        store.ReadCount.ShouldBe(0);
    }

    private static AuditLogHandler CreateHandler(TestAuditLogStore store, Role role) =>
        new(store, new AuthorizationService(new TestCurrentUser(role)));

    private sealed class TestCurrentUser(Role role) : ICurrentUser
    {
        public long Id => 42;

        public Role Role { get; } = role;

        public bool MustChangePassword => false;
    }

    private sealed class TestAuditLogStore : IAuditLogStore
    {
        public PagedAuditLogs Page { get; } = new([], 0, 0, 25);

        public int ReadCount { get; private set; }

        public AuditLogQuery? LastQuery { get; private set; }

        public Task<PagedAuditLogs> GetAsync(
            AuditLogQuery query,
            CancellationToken cancellationToken)
        {
            ReadCount++;
            LastQuery = query;
            return Task.FromResult(Page);
        }
    }
}
