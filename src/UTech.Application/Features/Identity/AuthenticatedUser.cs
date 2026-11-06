using UTech.Domain.Identity;

namespace UTech.Application.Features.Identity;

public sealed record AuthenticatedUser(
    long Id,
    string Username,
    string DisplayName,
    Role Role,
    bool MustChangePassword);
