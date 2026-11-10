using UTech.Application.Abstractions;
using UTech.Desktop.Resources;
using UTech.Domain.Identity;

namespace UTech.Desktop.Shell;

public sealed class NavigationService(
    IAuthorizationService authorizationService,
    ICurrentUser currentUser)
{
    private static readonly NavigationItem[] Items =
    [
        new(NavigationPage.Dashboard, Strings.NavDashboard, "\uE80F", Permission.ViewDashboard),
        new(NavigationPage.Reports, Strings.NavReports, "\uE9D2", Permission.ViewSalesHistory, Role.Owner),
        new(NavigationPage.Cashier, Strings.NavCashier, "\uE8C7", Permission.Sell),
        new(NavigationPage.Sales, Strings.NavSales, "\uE8A5", Permission.ViewSalesHistory),
        new(NavigationPage.CashSessions, Strings.NavCashSessions, "\uE8D7", Permission.ViewSalesHistory),
        new(
            NavigationPage.CashJournal,
            Strings.NavCashJournal,
            "\uE9D2",
            Permission.ViewCurrentCashJournal),
        new(NavigationPage.Products, Strings.NavProducts, "\uE7F4", Permission.ViewCatalog),
        new(NavigationPage.Stock, Strings.NavStock, "\uE8D1", Permission.ManageInventory, Role.Owner),
        new(NavigationPage.Users, Strings.NavUsers, "\uE77B", Permission.ManageUsers),
        new(NavigationPage.ReferenceData, Strings.NavReferenceData, "\uE8B7", Permission.ManageReferenceData),
        new(NavigationPage.Settings, Strings.NavSettings, "\uE713", Permission.ManageShopSettings),
        new(NavigationPage.Audit, Strings.NavAudit, "\uE81C", Permission.ViewAuditLog)
    ];

    public IReadOnlyList<NavigationItem> GetItems() =>
        Items.Where(item => CanNavigate(item.Page)).ToArray();

    public bool CanNavigate(NavigationPage page)
    {
        var item = Items.FirstOrDefault(candidate => candidate.Page == page);
        return item is not null
            && (item.RequiredRole is null || item.RequiredRole == currentUser.Role)
            && authorizationService.Ensure(item.RequiredPermission).IsSuccess;
    }

    public NavigationPage GetHomePage() =>
        CanNavigate(NavigationPage.Dashboard)
            ? NavigationPage.Dashboard
            : NavigationPage.Cashier;
}
