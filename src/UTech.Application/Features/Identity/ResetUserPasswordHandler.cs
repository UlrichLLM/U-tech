using UTech.Application.Abstractions;
using UTech.Application.Security;
using UTech.Domain.Common;
using UTech.Domain.Identity;

namespace UTech.Application.Features.Identity;

public sealed class ResetUserPasswordHandler(
    IIdentityStore identityStore,
    IPasswordHasher passwordHasher,
    IAuthorizationService authorizationService,
    ICurrentUser currentUser,
    IBusinessClock businessClock)
{
    public async Task<Result> ExecuteAsync(
        ResetUserPasswordCommand command,
        CancellationToken cancellationToken)
    {
        var authorization = authorizationService.Ensure(Permission.ManageUsers);
        if (!authorization.IsSuccess)
        {
            return authorization;
        }

        if (command.TemporaryPassword.Length < 8)
        {
            return Result.Failure(new Error(
                "Auth.PasswordTooShort",
                "Le mot de passe temporaire doit contenir au moins 8 caractères."));
        }

        var outcome = await identityStore.ResetUserPasswordAsync(
            command.UserId,
            passwordHasher.Hash(command.TemporaryPassword),
            currentUser.Id,
            businessClock.UtcNow,
            cancellationToken);
        return outcome == UserChangeOutcome.Succeeded
            ? Result.Success()
            : Result.Failure(UserManagementErrors.For(outcome));
    }
}
