using UTech.Domain.Identity;

namespace UTech.Application.Features.Identity;

public sealed record ChangeUserRoleCommand(long UserId, Role Role);
