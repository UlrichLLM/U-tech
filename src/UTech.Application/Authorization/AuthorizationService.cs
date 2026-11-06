using UTech.Application.Abstractions;
using UTech.Domain.Common;
using UTech.Domain.Identity;

namespace UTech.Application.Authorization;

public sealed class AuthorizationService(ICurrentUser currentUser) : IAuthorizationService
{
    public Result Ensure(Permission permission) =>
        currentUser.Id > 0 && Permissions.For(currentUser.Role).Contains(permission)
            ? Result.Success()
            : Result.Failure(new Error("Auth.Forbidden", "Vous n'êtes pas autorisé à effectuer cette action."));
}
