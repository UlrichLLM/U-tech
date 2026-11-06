using UTech.Application.Abstractions;
using UTech.Application.Authorization;
using UTech.Application.Features.Cash;
using UTech.Application.Features.Identity;
using UTech.Desktop.Features.Sales;
using UTech.Domain.Identity;

namespace UTech.Desktop.Tests.Sales;

public sealed class CashSessionHistoryViewModelTests
{
    [Fact]
    public async Task InitializeAndNavigate_AppliesFiltersAndMaintainsPageState()
    {
        var store = new MemoryCashSessionHistoryStore();
        var currentUser = new TestCurrentUser(Role.Owner);
        var handler = new CashSessionHistoryHandler(
            store,
            new AuthorizationService(currentUser));
        var viewModel = new CashSessionHistoryViewModel(handler);
        var sellers = new[]
        {
            new UserSummary(7, "seller", "Vendeur", Role.Seller, true, false)
        };

        await viewModel.InitializeAsync(sellers, TestContext.Current.CancellationToken);

        Assert.Equal(25, viewModel.Sessions.Count);
        Assert.True(viewModel.CanGoToNextPage);
        Assert.Equal("Page 1 sur 2 — 30 session(s)", viewModel.PageDescription);
        Assert.Single(viewModel.Sellers);

        viewModel.FromDate = new DateTime(2026, 11, 1);
        viewModel.ToDate = new DateTime(2026, 11, 5);
        viewModel.SelectedSellerId = 7;
        await viewModel.NextPageCommand.ExecuteAsync(null);

        Assert.Equal(1, viewModel.PageIndex);
        Assert.Equal(5, viewModel.Sessions.Count);
        Assert.Equal(new DateOnly(2026, 11, 1), store.LastQuery?.FromDate);
        Assert.Equal(new DateOnly(2026, 11, 5), store.LastQuery?.ToDate);
        Assert.Equal(7, store.LastQuery?.OpenedByUserId);
        Assert.False(viewModel.CanGoToNextPage);
        Assert.True(viewModel.CanGoToPreviousPage);

        await viewModel.ClearFiltersCommand.ExecuteAsync(null);

        Assert.Null(viewModel.FromDate);
        Assert.Null(viewModel.ToDate);
        Assert.Null(viewModel.SelectedSellerId);
        Assert.Equal(0, viewModel.PageIndex);
        Assert.True(viewModel.CanGoToNextPage);
    }

    private sealed class TestCurrentUser(Role role) : ICurrentUser
    {
        public long Id => 42;

        public Role Role { get; } = role;

        public bool MustChangePassword => false;
    }

    private sealed class MemoryCashSessionHistoryStore : ICashSessionHistoryStore
    {
        private readonly CashSessionHistoryItem[] _items = Enumerable
            .Range(1, 30)
            .Select(index => new CashSessionHistoryItem(
                index,
                new DateOnly(2026, 11, 5),
                new DateTime(2026, 11, 5, 8, 0, 0, DateTimeKind.Utc),
                "Vendeur",
                20_000,
                false,
                new DateTime(2026, 11, 5, 16, 0, 0, DateTimeKind.Utc),
                50_000,
                50_000,
                0,
                null,
                20_000,
                30_000,
                null,
                null))
            .ToArray();

        public CashSessionHistoryQuery? LastQuery { get; private set; }

        public Task<PagedCashSessionHistory> GetHistoryAsync(
            CashSessionHistoryQuery query,
            CancellationToken cancellationToken)
        {
            LastQuery = query;
            var items = _items
                .Skip(query.PageIndex * query.PageSize)
                .Take(query.PageSize)
                .ToArray();
            return Task.FromResult(new PagedCashSessionHistory(
                items,
                _items.Length,
                query.PageIndex,
                query.PageSize));
        }
    }
}
