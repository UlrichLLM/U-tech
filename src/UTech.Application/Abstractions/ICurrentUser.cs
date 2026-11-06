using UTech.Domain.Identity;

namespace UTech.Application.Abstractions;

public interface ICurrentUser
{
    public long Id { get; }

    public Role Role { get; }

    public bool MustChangePassword { get; }
}
