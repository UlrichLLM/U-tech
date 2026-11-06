using Shouldly;
using UTech.Application.Features.Identity;
using UTech.Domain.Identity;

namespace UTech.Application.Tests.Identity;

public sealed class UserSessionTests
{
    [Fact]
    public void SignIn_ExposesRequiredPasswordChange()
    {
        var session = new UserSession();
        session.SignIn(new AuthenticatedUser(42, "seller", "Vendeur", Role.Seller, true));

        session.MustChangePassword.ShouldBeTrue();

        session.SignOut();

        session.MustChangePassword.ShouldBeFalse();
    }

    [Fact]
    public void SignOut_ClearsAuthenticatedUser()
    {
        var session = new UserSession();
        session.SignIn(new AuthenticatedUser(42, "owner", "Propriétaire", Role.Owner, false));

        session.SignOut();

        session.Id.ShouldBe(0);
        session.Role.ShouldBe(Role.Seller);
    }
}
