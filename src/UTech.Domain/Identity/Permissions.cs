namespace UTech.Domain.Identity;

public static class Permissions
{
    private static readonly IReadOnlySet<Permission> SellerPermissions = new HashSet<Permission>
    {
        Permission.SignIn,
        Permission.ChangeOwnPassword,
        Permission.Sell,
        Permission.ApplyDiscount,
        Permission.ViewCatalog,
        Permission.ViewCurrentCashJournal,
        Permission.ReprintCurrentTicket,
        Permission.IssueInvoice,
        Permission.ManageCashSession
    };

    public static IReadOnlySet<Permission> For(Role role) => role switch
    {
        Role.Owner => Enum.GetValues<Permission>().ToHashSet(),
        Role.Seller => SellerPermissions,
        _ => throw new ArgumentOutOfRangeException(nameof(role))
    };
}
