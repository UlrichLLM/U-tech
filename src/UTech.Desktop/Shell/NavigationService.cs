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
        new(NavigationPage.Cashier, Strings.NavCashier, "\uE8C7", Strings.NavGroupSales, Permission.Sell),
        new(
            NavigationPage.CashJournal,
            Strings.NavCashJournal,
            "\uE8BF",
            Strings.NavGroupSales,
            Permission.ViewCurrentCashJournal),
        new(NavigationPage.Sales, Strings.NavSales, "\uE8A5", Strings.NavGroupSales, Permission.ViewSalesHistory),
        new(NavigationPage.Dashboard, Strings.NavDashboard, "\uE80F", Strings.NavGroupManagement, Permission.ViewDashboard),
        new(NavigationPage.Reports, Strings.NavReports, "\uE9D2", Strings.NavGroupManagement, Permission.ViewSalesHistory, Role.Owner),
        new(NavigationPage.CashSessions, Strings.NavCashSessions, "\uE8D7", Strings.NavGroupManagement, Permission.ViewSalesHistory),
        new(NavigationPage.Products, Strings.NavProducts, "\uE7F4", Strings.NavGroupCatalog, Permission.ViewCatalog),
        new(NavigationPage.Stock, Strings.NavStock, "\uE8D1", Strings.NavGroupCatalog, Permission.ManageInventory, Role.Owner),
        new(NavigationPage.ReferenceData, Strings.NavReferenceData, "\uE8B7", Strings.NavGroupCatalog, Permission.ManageReferenceData),
        new(NavigationPage.Users, Strings.NavUsers, "\uE77B", Strings.NavGroupAdministration, Permission.ManageUsers),
        new(NavigationPage.Settings, Strings.NavSettings, "\uE713", Strings.NavGroupAdministration, Permission.ManageShopSettings),
        new(NavigationPage.Audit, Strings.NavAudit, "\uE81C", Strings.NavGroupAdministration, Permission.ViewAuditLog)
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
