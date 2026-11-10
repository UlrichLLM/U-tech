using UTech.Application.Abstractions;
using UTech.Domain.Common;
using UTech.Domain.Identity;

namespace UTech.Application.Features.Identity;

public sealed class ResetApplicationHandler(
    UserSession userSession,
    SignInHandler signInHandler,
    IApplicationResetService resetService)
{
    public async Task<Result<ApplicationResetInfo>> ExecuteAsync(
        ResetApplicationCommand command,
        CancellationToken cancellationToken)
    {
        var sessionUser = userSession.User;
        if (sessionUser is null || sessionUser.Role != Role.Owner)
        {
            return Forbidden();
        }

        var authentication = await signInHandler.ExecuteAsync(
            new SignInCommand(sessionUser.Username, command.Password),
            cancellationToken);
        if (!authentication.IsSuccess)
        {
            return Result<ApplicationResetInfo>.Failure(authentication.Error);
        }

        if (authentication.Value.Id != sessionUser.Id
            || authentication.Value.Role != Role.Owner)
        {
            return Forbidden();
        }

        if (authentication.Value.MustChangePassword)
        {
            return Result<ApplicationResetInfo>.Failure(new Error(
                "Reset.PasswordChangeRequired",
                "Changez le mot de passe du propriétaire avant de réinitialiser l'application."));
        }

        return await resetService.ResetAsync(cancellationToken);
    }

    private static Result<ApplicationResetInfo> Forbidden() =>
        Result<ApplicationResetInfo>.Failure(new Error(
            "Reset.Forbidden",
            "Seul le propriétaire peut réinitialiser l'application."));
}
