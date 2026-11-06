using UTech.Application.Abstractions;
using UTech.Domain.Common;
using UTech.Domain.Identity;

namespace UTech.Application.Features.Cash;

public sealed record OpenCashSessionCommand(long OpeningFloatAr);

public sealed class OpenCashSessionHandler(
    ICashSessionStore store,
    IAuthorizationService authorizationService,
    ICurrentUser currentUser,
    IBusinessClock businessClock)
{
    public async Task<Result> ExecuteAsync(
        OpenCashSessionCommand command,
        CancellationToken cancellationToken)
    {
        var authorization = authorizationService.Ensure(Permission.ManageCashSession);
        if (!authorization.IsSuccess)
        {
            return authorization;
        }

        if (command.OpeningFloatAr < 0)
        {
            return Result.Failure(new Error(
                "Cash.Session.InvalidOpeningFloat",
                "Le fond de caisse ne peut pas être négatif."));
        }

        var outcome = await store.OpenAsync(
            command.OpeningFloatAr,
            currentUser.Id,
            businessClock.UtcNow,
            businessClock.Today,
            cancellationToken);
        return outcome switch
        {
            CashSessionOpenOutcome.Succeeded => Result.Success(),
            CashSessionOpenOutcome.AlreadyOpen => Result.Failure(new Error(
                "Cash.Session.AlreadyOpen",
                "Une session de caisse est déjà ouverte.")),
            CashSessionOpenOutcome.PreviousSessionRequiresClosure => Result.Failure(new Error(
                "Cash.Session.PreviousDayRequiresClosure",
                "La session de la veille doit être clôturée avant d'ouvrir la caisse.")),
            _ => throw new InvalidOperationException("Unknown cash session open outcome.")
        };
    }

    public async Task<Result<CashSessionStatus>> GetSessionStatusAsync(
        CancellationToken cancellationToken)
    {
        var authorization = authorizationService.Ensure(Permission.ManageCashSession);
        return authorization.IsSuccess
            ? Result<CashSessionStatus>.Success(await store.GetSessionStatusAsync(
                businessClock.Today,
                cancellationToken))
            : Result<CashSessionStatus>.Failure(authorization.Error);
    }
}
