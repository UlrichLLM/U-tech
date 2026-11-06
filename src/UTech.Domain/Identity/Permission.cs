namespace UTech.Domain.Identity;

#pragma warning disable CA1711 // The documented authorization contract names this type Permission (M0-09).
public enum Permission
{
    SignIn,
    ChangeOwnPassword,
    Sell,
    ApplyDiscount,
    ViewCatalog,
    ViewCostAndMargin,
    ViewCurrentCashJournal,
    ViewSalesHistory,
    ReprintCurrentTicket,
    IssueInvoice,
    CancelSale,
    ManageCashSession,
    ConfirmRemittance,
    ManageCatalog,
    ManageInventory,
    ManageReferenceData,
    ViewDashboard,
    ManageUsers,
    ManageShopSettings,
    ViewAuditLog
}
#pragma warning restore CA1711
