using UTech.Application.Abstractions;
using UTech.Application.Features.Audit;
using UTech.Application.Features.Identity;
using UTech.Desktop.Features.Audit;
using UTech.Domain.Common;
using UTech.Domain.Identity;

namespace UTech.Desktop.Tests.Audit;

public sealed class AuditViewModelTests
{
    [Fact]
    public async Task Initialize_LoadsUsersAndFirstPage()
    {
        var store = new MemoryAuditLogStore
        {
            Page = new PagedAuditLogs(
                [new AuditLogItem(1, new DateTime(2026, 11, 25, 8, 0, 0, DateTimeKind.Utc), "Proprietaire", "SignIn", "User", null, null)],
                1,
                0,
                25)
        };
        var viewModel = CreateViewModel(store);

        await viewModel.InitializeAsync(
            [new UserSummary(1, "owner", "Proprietaire", Role.Owner, true, false)],
            TestContext.Current.CancellationToken);

        Assert.Single(viewModel.Users);
        Assert.Single(viewModel.Entries);
        Assert.True(viewModel.HasEntries);
        Assert.Contains("1/1", viewModel.PageDescription, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Load_WithFilters_ForwardsNormalizedQuery()
    {
        var store = new MemoryAuditLogStore();
        var viewModel = CreateViewModel(store);
        await viewModel.InitializeAsync([], TestContext.Current.CancellationToken);
        viewModel.ActionFilter = "Sale";
        viewModel.SelectedUserId = 2;

        await viewModel.LoadCommand.ExecuteAsync(null);

        Assert.NotNull(store.LastQuery);
        Assert.Equal("Sale", store.LastQuery!.Action);
        Assert.Equal(2, store.LastQuery!.UserId);
    }

    [Fact]
    public async Task Clear_ResetsFiltersAndEntries()
    {
        var store = new MemoryAuditLogStore();
        var viewModel = CreateViewModel(store);
        await viewModel.InitializeAsync([], TestContext.Current.CancellationToken);
        viewModel.ActionFilter = "Sale";

        viewModel.Clear();

        Assert.Empty(viewModel.Entries);
        Assert.Empty(viewModel.Users);
        Assert.Equal(string.Empty, viewModel.ActionFilter);
        Assert.Null(viewModel.SelectedUserId);
    }

    private static AuditViewModel CreateViewModel(MemoryAuditLogStore store) =>
        new(new AuditLogHandler(store, new AllowAllAuthorizationService()));

    private sealed class MemoryAuditLogStore : IAuditLogStore
    {
        public PagedAuditLogs Page { get; set; } = new([], 0, 0, 25);

        public AuditLogQuery? LastQuery { get; private set; }

        public Task<PagedAuditLogs> GetAsync(
            AuditLogQuery query,
            CancellationToken cancellationToken)
        {
            LastQuery = query;
            return Task.FromResult(Page);
        }
    }

    private sealed class AllowAllAuthorizationService : IAuthorizationService
    {
        public Result Ensure(Permission permission) => Result.Success();
    }
}
