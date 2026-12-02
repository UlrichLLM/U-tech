using System.Globalization;
using System.Windows;
using UTech.Application.Abstractions;
using UTech.Application.Authorization;
using UTech.Application.Features.Identity;
using UTech.Desktop.Shell;
using UTech.Domain.Identity;

namespace UTech.Desktop.Tests.Shell;

public sealed class NavigationServiceTests
{
    private static readonly string[] OwnerNavigationGroups =
        ["Vente", "Pilotage", "Catalogue", "Administration"];
    private static readonly string[] SellerNavigationGroups = ["Vente", "Catalogue"];

    [Fact]
    public void GetItems_SellerSeesOnlyCashierJournalAndReadOnlyCatalogPages()
    {
        var navigation = CreateNavigation(Role.Seller);

        Assert.Equal(
            [
                NavigationPage.Cashier,
                NavigationPage.CashJournal,
                NavigationPage.Products
            ],
            navigation.GetItems().Select(item => item.Page));
    }

    [Fact]
    public void GetItems_OwnerSeesAllCurrentOwnerPages()
    {
        var navigation = CreateNavigation(Role.Owner);

        Assert.Equal(
            [
                NavigationPage.Cashier,
                NavigationPage.CashJournal,
                NavigationPage.Sales,
                NavigationPage.Dashboard,
                NavigationPage.Reports,
                NavigationPage.CashSessions,
                NavigationPage.Products,
                NavigationPage.Stock,
                NavigationPage.ReferenceData,
                NavigationPage.Users,
                NavigationPage.Settings,
                NavigationPage.Audit
            ],
            navigation.GetItems().Select(item => item.Page));
    }

    [Theory]
    [InlineData(Role.Owner)]
    [InlineData(Role.Seller)]
    public void GetItems_UsesDistinctIconsForEveryVisiblePage(Role role)
    {
        var items = CreateNavigation(role).GetItems();

        Assert.Equal(items.Count, items.Select(item => item.IconGlyph).Distinct().Count());
    }

    [Theory]
    [InlineData(Role.Seller, NavigationPage.Cashier)]
    [InlineData(Role.Owner, NavigationPage.Dashboard)]
    public void GetHomePage_RedirectsToRoleHome(Role role, NavigationPage expected)
    {
        Assert.Equal(expected, CreateNavigation(role).GetHomePage());
    }

    [Fact]
    public void CanNavigate_SellerCannotOpenOwnerPages()
    {
        var navigation = CreateNavigation(Role.Seller);

        Assert.False(navigation.CanNavigate(NavigationPage.Sales));
        Assert.False(navigation.CanNavigate(NavigationPage.Users));
        Assert.False(navigation.CanNavigate(NavigationPage.Stock));
        Assert.False(navigation.CanNavigate(NavigationPage.Reports));
        Assert.True(navigation.CanNavigate(NavigationPage.Cashier));
        Assert.True(navigation.CanNavigate(NavigationPage.CashJournal));
    }

    [Theory]
    [InlineData(Role.Seller, NavigationPage.Cashier)]
    [InlineData(Role.Owner, NavigationPage.Dashboard)]
    public void OnSignedIn_LoadsAllowedItemsAndSelectsRoleHome(
        Role role,
        NavigationPage expectedHome)
    {
        var session = new UserSession();
        session.SignIn(new AuthenticatedUser(42, "user", "Nom affiché", role, false));
        var viewModel = new ShellViewModel(CreateNavigation(role), session);

        viewModel.OnSignedIn();

        Assert.Equal(expectedHome, viewModel.CurrentPage);
        Assert.Equal(
            role == Role.Owner ? 12 : 3,
            viewModel.NavigationItems.Count);
        Assert.Equal(
            role == Role.Owner
                ? OwnerNavigationGroups
                : SellerNavigationGroups,
            viewModel.NavigationGroups.Select(group => group.Label));
        Assert.Equal("Nom affiché", viewModel.UserDisplayName);
        Assert.Equal(
            role == Role.Owner ? "Propriétaire" : "Vendeur",
            viewModel.UserRoleText);

        viewModel.Clear();

        Assert.Empty(viewModel.NavigationItems);
        Assert.Empty(viewModel.NavigationGroups);
        Assert.Null(viewModel.CurrentPage);
    }

    [Fact]
    public void Navigate_UpdatesCurrentPageTitleAndActiveMenuItem()
    {
        var session = new UserSession();
        session.SignIn(new AuthenticatedUser(42, "owner", "Nom affiché", Role.Owner, false));
        var viewModel = new ShellViewModel(CreateNavigation(Role.Owner), session);
        viewModel.OnSignedIn();

        var salesItem = Assert.Single(
            viewModel.NavigationItems,
            item => item.Page == NavigationPage.Sales);
        viewModel.NavigateCommand.Execute(salesItem.Page);

        Assert.Equal(NavigationPage.Sales, viewModel.CurrentPage);
        Assert.Equal(salesItem.Label, viewModel.PageTitle);
        Assert.True(salesItem.IsActive);
        Assert.Single(viewModel.NavigationItems, item => item.IsActive);
    }

    [Theory]
    [InlineData(NavigationPage.Cashier, "Cashier", Visibility.Visible)]
    [InlineData(NavigationPage.Sales, "Cashier", Visibility.Collapsed)]
    [InlineData(NavigationPage.CashJournal, "Cashier,CashJournal", Visibility.Visible)]
    public void PageVisibilityConverter_ShowsOnlyMatchingNavigationPage(
        NavigationPage currentPage,
        string targetPages,
        Visibility expected)
    {
        var converter = new PageVisibilityConverter();

        var visibility = converter.Convert(
            currentPage,
            typeof(Visibility),
            targetPages,
            CultureInfo.InvariantCulture);

        Assert.Equal(expected, visibility);
    }

    private static NavigationService CreateNavigation(Role role)
    {
        var currentUser = new TestCurrentUser(role);
        return new NavigationService(new AuthorizationService(currentUser), currentUser);
    }

    private sealed class TestCurrentUser(Role role) : ICurrentUser
    {
        public long Id => 42;

        public Role Role { get; } = role;

        public bool MustChangePassword => false;
    }
}
