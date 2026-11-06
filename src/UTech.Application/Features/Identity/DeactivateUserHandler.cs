using UTech.Application.Abstractions;
using UTech.Domain.Common;
using UTech.Domain.Identity;

namespace UTech.Application.Features.Identity;

public sealed class DeactivateUserHandler(
    IIdentityStore identityStore,
    IAuthorizationService authorizationService,
    ICurrentUser currentUser,
    IBusinessClock businessClock)
{
    public async Task<Result> ExecuteAsync(
        DeactivateUserCommand command,
        CancellationToken cancellationToken)
    {
        var authorization = authorizationService.Ensure(Permission.ManageUsers);
        if (!authorization.IsSuccess)
        {
            return authorization;
        }

        var outcome = await identityStore.DeactivateUserAsync(
            command.UserId,
            currentUser.Id,
            businessClock.UtcNow,
            cancellationToken);
        return outcome == UserChangeOutcome.Succeeded
            ? Result.Success()
            : Result.Failure(UserManagementErrors.For(outcome));
    }
}
