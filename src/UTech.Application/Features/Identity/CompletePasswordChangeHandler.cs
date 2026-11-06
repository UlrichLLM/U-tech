using UTech.Application.Abstractions;
using UTech.Application.Security;
using UTech.Domain.Common;
using UTech.Domain.Identity;

namespace UTech.Application.Features.Identity;

public sealed class CompletePasswordChangeHandler(
    IIdentityStore identityStore,
    IPasswordHasher passwordHasher,
    IAuthorizationService authorizationService,
    ICurrentUser currentUser,
    IBusinessClock businessClock)
{
    public async Task<Result> ExecuteAsync(
        CompletePasswordChangeCommand command,
        CancellationToken cancellationToken)
    {
        var authorization = authorizationService.Ensure(Permission.ChangeOwnPassword);
        if (!authorization.IsSuccess)
        {
            return authorization;
        }

        if (!currentUser.MustChangePassword)
        {
            return Result.Failure(UserManagementErrors.For(UserChangeOutcome.PasswordChangeNotRequired));
        }

        if (command.NewPassword.Length < 8)
        {
            return Result.Failure(new Error(
                "Auth.PasswordTooShort",
                "Le nouveau mot de passe doit contenir au moins 8 caractères."));
        }

        var outcome = await identityStore.CompletePasswordChangeAsync(
            currentUser.Id,
            passwordHasher.Hash(command.NewPassword),
            businessClock.UtcNow,
            cancellationToken);
        return outcome == UserChangeOutcome.Succeeded
            ? Result.Success()
            : Result.Failure(UserManagementErrors.For(outcome));
    }
}
