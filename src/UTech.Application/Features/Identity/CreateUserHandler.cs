using UTech.Application.Abstractions;
using UTech.Application.Security;
using UTech.Domain.Common;
using UTech.Domain.Identity;

namespace UTech.Application.Features.Identity;

public sealed class CreateUserHandler(
    IIdentityStore identityStore,
    IPasswordHasher passwordHasher,
    IAuthorizationService authorizationService,
    ICurrentUser currentUser,
    IBusinessClock businessClock)
{
    public async Task<Result> ExecuteAsync(
        CreateUserCommand command,
        CancellationToken cancellationToken)
    {
        var authorization = authorizationService.Ensure(Permission.ManageUsers);
        if (!authorization.IsSuccess)
        {
            return authorization;
        }

        if (command.Password.Length < 8)
        {
            return Result.Failure(new Error(
                "Auth.PasswordTooShort",
                "Le mot de passe doit contenir au moins 8 caractères."));
        }

        var userResult = User.Create(
            command.Username,
            command.DisplayName,
            command.Role,
            passwordHasher.Hash(command.Password),
            businessClock.UtcNow);
        if (!userResult.IsSuccess)
        {
            return Result.Failure(userResult.Error);
        }

        var outcome = await identityStore.CreateUserAsync(
            userResult.Value,
            currentUser.Id,
            cancellationToken);
        return outcome == UserChangeOutcome.Succeeded
            ? Result.Success()
            : Result.Failure(UserManagementErrors.For(outcome));
    }
}
