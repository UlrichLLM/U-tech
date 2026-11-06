using Shouldly;
using UTech.Domain.Identity;

namespace UTech.Application.Tests.Invoices;

public sealed class InvoicePermissionTests
{
    [Theory]
    [InlineData(Role.Owner)]
    [InlineData(Role.Seller)]
    public void IssueInvoice_IsGrantedToAuthenticatedRoles(Role role)
    {
        Permissions.For(role).ShouldContain(Permission.IssueInvoice);
    }
}
