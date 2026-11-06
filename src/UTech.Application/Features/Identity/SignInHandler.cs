using UTech.Application.Abstractions;
using UTech.Application.Security;
using UTech.Domain.Common;

namespace UTech.Application.Features.Identity;

public sealed class SignInHandler(
    IIdentityStore identityStore,
    IPasswordHasher passwordHasher,
    IBusinessClock businessClock)
{
    public async Task<Result<AuthenticatedUser>> ExecuteAsync(
        SignInCommand command,
        CancellationToken cancellationToken)
    {
        var now = businessClock.UtcNow;
        var username = command.Username.Trim();
        if (username.Length == 0 || command.Password.Length == 0)
        {
            await identityStore.RecordSignInAttemptAsync(null, false, now, cancellationToken);
            return InvalidCredentials();
        }

        var user = await identityStore.FindByUsernameAsync(username, cancellationToken);
        if (user is null || !user.IsActive)
        {
            await identityStore.RecordSignInAttemptAsync(user, false, now, cancellationToken);
            return InvalidCredentials();
        }

        if (user.IsLocked(now))
        {
            await identityStore.RecordSignInAttemptAsync(user, false, now, cancellationToken);
            return Locked();
        }

        if (!passwordHasher.Verify(command.Password, user.PasswordHash))
        {
            user.RecordFailedSignIn(now);
            await identityStore.RecordSignInAttemptAsync(user, false, now, cancellationToken);
            return user.IsLocked(now) ? Locked() : InvalidCredentials();
        }

        user.RecordSuccessfulSignIn();
        await identityStore.RecordSignInAttemptAsync(user, true, now, cancellationToken);

        return Result<AuthenticatedUser>.Success(new AuthenticatedUser(
            user.Id,
            user.Username,
            user.DisplayName,
            user.Role,
            user.MustChangePassword));
    }

    private static Result<AuthenticatedUser> InvalidCredentials() =>
        Result<AuthenticatedUser>.Failure(new Error(
            "Auth.InvalidCredentials",
            "Nom d'utilisateur ou mot de passe incorrect."));

    private static Result<AuthenticatedUser> Locked() =>
        Result<AuthenticatedUser>.Failure(new Error(
            "Auth.Locked",
            "Le compte est temporairement verrouillé."));
}
