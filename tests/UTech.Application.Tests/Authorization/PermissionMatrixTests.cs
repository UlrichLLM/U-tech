using Shouldly;
using UTech.Domain.Identity;

namespace UTech.Application.Tests.Authorization;

public sealed class PermissionMatrixTests
{
    [Theory]
    [InlineData(Role.Seller, Permission.SignIn, true)]
    [InlineData(Role.Seller, Permission.ChangeOwnPassword, true)]
    [InlineData(Role.Seller, Permission.Sell, true)]
    [InlineData(Role.Seller, Permission.ApplyDiscount, true)]
    [InlineData(Role.Seller, Permission.ViewCatalog, true)]
    [InlineData(Role.Seller, Permission.ViewCostAndMargin, false)]
    [InlineData(Role.Seller, Permission.ViewCurrentCashJournal, true)]
    [InlineData(Role.Seller, Permission.ViewSalesHistory, false)]
    [InlineData(Role.Seller, Permission.ReprintCurrentTicket, true)]
    [InlineData(Role.Seller, Permission.IssueInvoice, false)]
    [InlineData(Role.Seller, Permission.CancelSale, false)]
    [InlineData(Role.Seller, Permission.ManageCashSession, true)]
    [InlineData(Role.Seller, Permission.ConfirmRemittance, false)]
    [InlineData(Role.Seller, Permission.ManageCatalog, false)]
    [InlineData(Role.Seller, Permission.ManageInventory, false)]
    [InlineData(Role.Seller, Permission.ManageReferenceData, false)]
    [InlineData(Role.Seller, Permission.ViewDashboard, false)]
    [InlineData(Role.Seller, Permission.ManageUsers, false)]
    [InlineData(Role.Seller, Permission.ManageShopSettings, false)]
    [InlineData(Role.Seller, Permission.ViewAuditLog, false)]
    [InlineData(Role.Owner, Permission.SignIn, true)]
    [InlineData(Role.Owner, Permission.ChangeOwnPassword, true)]
    [InlineData(Role.Owner, Permission.Sell, true)]
    [InlineData(Role.Owner, Permission.ApplyDiscount, true)]
    [InlineData(Role.Owner, Permission.ViewCatalog, true)]
    [InlineData(Role.Owner, Permission.ViewCostAndMargin, true)]
    [InlineData(Role.Owner, Permission.ViewCurrentCashJournal, true)]
    [InlineData(Role.Owner, Permission.ViewSalesHistory, true)]
    [InlineData(Role.Owner, Permission.ReprintCurrentTicket, true)]
    [InlineData(Role.Owner, Permission.IssueInvoice, true)]
    [InlineData(Role.Owner, Permission.CancelSale, true)]
    [InlineData(Role.Owner, Permission.ManageCashSession, true)]
    [InlineData(Role.Owner, Permission.ConfirmRemittance, true)]
    [InlineData(Role.Owner, Permission.ManageCatalog, true)]
    [InlineData(Role.Owner, Permission.ManageInventory, true)]
    [InlineData(Role.Owner, Permission.ManageReferenceData, true)]
    [InlineData(Role.Owner, Permission.ViewDashboard, true)]
    [InlineData(Role.Owner, Permission.ManageUsers, true)]
    [InlineData(Role.Owner, Permission.ManageShopSettings, true)]
    [InlineData(Role.Owner, Permission.ViewAuditLog, true)]
    public void ForRole_ReturnsDocumentedPermissions(Role role, Permission permission, bool expected)
    {
        Permissions.For(role).Contains(permission).ShouldBe(expected);
    }
}
