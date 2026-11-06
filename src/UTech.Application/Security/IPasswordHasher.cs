using UTech.Domain.Identity;

namespace UTech.Application.Security;

public interface IPasswordHasher
{
    public PasswordHash Hash(string password);

    public bool Verify(string password, PasswordHash hash);
}
