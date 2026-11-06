using Shouldly;
using UTech.Application.Abstractions;
using UTech.Application.Authorization;
using UTech.Domain.Identity;

namespace UTech.Application.Tests.Authorization;

public sealed class AuthorizationServiceTests
{
    [Fact]
    public void Ensure_WhenSellerAttemptsToCancelSale_ReturnsForbidden()
    {
        var service = new AuthorizationService(new TestCurrentUser(Role.Seller));

        var result = service.Ensure(Permission.CancelSale);

        result.IsSuccess.ShouldBeFalse();
        result.Error.Code.ShouldBe("Auth.Forbidden");
    }

    [Fact]
    public void Ensure_WhenOwnerAttemptsToCancelSale_Succeeds()
    {
        var service = new AuthorizationService(new TestCurrentUser(Role.Owner));

        service.Ensure(Permission.CancelSale).IsSuccess.ShouldBeTrue();
    }

    [Fact]
    public void Ensure_WhenNoUserIsSignedIn_ReturnsForbidden()
    {
        var service = new AuthorizationService(new TestCurrentUser(Role.Owner, 0));

        service.Ensure(Permission.ManageUsers).Error.Code.ShouldBe("Auth.Forbidden");
    }

    private sealed class TestCurrentUser(Role role, long id = 1) : ICurrentUser
    {
        public long Id => id;
        public Role Role => role;
        public bool MustChangePassword => false;
    }
}
