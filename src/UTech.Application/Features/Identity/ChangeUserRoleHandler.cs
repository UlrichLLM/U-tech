using UTech.Application.Abstractions;
using UTech.Domain.Common;
using UTech.Domain.Identity;

namespace UTech.Application.Features.Identity;

public sealed class ChangeUserRoleHandler(
    IIdentityStore identityStore,
    IAuthorizationService authorizationService,
    ICurrentUser currentUser,
    IBusinessClock businessClock)
{
    public async Task<Result> ExecuteAsync(
        ChangeUserRoleCommand command,
        CancellationToken cancellationToken)
    {
        var authorization = authorizationService.Ensure(Permission.ManageUsers);
        if (!authorization.IsSuccess)
        {
            return authorization;
        }

        if (!Enum.IsDefined(command.Role))
        {
            return Result.Failure(new Error("Identity.InvalidRole", "Le rôle est invalide."));
        }

        var outcome = await identityStore.ChangeUserRoleAsync(
            command.UserId,
            command.Role,
            currentUser.Id,
            businessClock.UtcNow,
            cancellationToken);
        return outcome == UserChangeOutcome.Succeeded
            ? Result.Success()
            : Result.Failure(UserManagementErrors.For(outcome));
    }
}
