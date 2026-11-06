using UTech.Application.Abstractions;
using UTech.Domain.Identity;

namespace UTech.Application.Features.Identity;

public sealed class UserSession : ICurrentUser
{
    private AuthenticatedUser? _user;

    public long Id => _user?.Id ?? 0;

    public Role Role => _user?.Role ?? Role.Seller;

    public bool MustChangePassword => _user?.MustChangePassword ?? false;

    public AuthenticatedUser? User => _user;

    public void SignIn(AuthenticatedUser user)
    {
        ArgumentNullException.ThrowIfNull(user);
        _user = user;
    }

    public void SignOut() => _user = null;
}
