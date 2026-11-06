using UTech.Domain.Identity;

namespace UTech.Application.Features.Identity;

public sealed record CreateUserCommand(
    string Username,
    string DisplayName,
    Role Role,
    string Password);
