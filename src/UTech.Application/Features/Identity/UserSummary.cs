using UTech.Domain.Identity;

namespace UTech.Application.Features.Identity;

public sealed record UserSummary(
    long Id,
    string Username,
    string DisplayName,
    Role Role,
    bool IsActive,
    bool MustChangePassword);
