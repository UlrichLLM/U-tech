using UTech.Application.Abstractions;
using UTech.Domain.Common;
using UTech.Domain.Identity;

namespace UTech.Application.Features.Cash;

public sealed record PendingCashRemittance(
    long RemittanceId,
    long CashSessionId,
    DateOnly BusinessDate,
    long AmountAr);

public enum CashRemittanceConfirmationOutcome
{
    Succeeded,
    NotFound,
    AlreadyConfirmed
}

public sealed class CashRemittanceHandler(
    ICashRemittanceStore store,
    IAuthorizationService authorizationService,
    ICurrentUser currentUser,
    IBusinessClock businessClock)
{
    public async Task<Result<IReadOnlyList<PendingCashRemittance>>> GetPendingAsync(
        CancellationToken cancellationToken)
    {
        var authorization = authorizationService.Ensure(Permission.ConfirmRemittance);
        if (!authorization.IsSuccess)
        {
            return Result<IReadOnlyList<PendingCashRemittance>>.Failure(authorization.Error);
        }

        return Result<IReadOnlyList<PendingCashRemittance>>.Success(
            await store.GetPendingAsync(cancellationToken));
    }

    public async Task<Result> ConfirmReceivedAsync(
        long remittanceId,
        CancellationToken cancellationToken)
    {
        var authorization = authorizationService.Ensure(Permission.ConfirmRemittance);
        if (!authorization.IsSuccess)
        {
            return authorization;
        }

        if (remittanceId <= 0)
        {
            return Result.Failure(new Error(
                "Cash.Remittance.InvalidId",
                "La remise sélectionnée est invalide."));
        }

        var outcome = await store.ConfirmReceivedAsync(
            remittanceId,
            currentUser.Id,
            businessClock.UtcNow,
            cancellationToken);
        return outcome switch
        {
            CashRemittanceConfirmationOutcome.Succeeded => Result.Success(),
            CashRemittanceConfirmationOutcome.NotFound => Result.Failure(new Error(
                "Cash.Remittance.NotFound",
                "La remise n'existe pas ou a déjà été supprimée.")),
            CashRemittanceConfirmationOutcome.AlreadyConfirmed => Result.Failure(new Error(
                "Cash.Remittance.AlreadyConfirmed",
                "Cette remise a déjà été confirmée.")),
            _ => throw new InvalidOperationException("Unknown remittance confirmation outcome.")
        };
    }
}
