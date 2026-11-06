using UTech.Application.Abstractions;
using UTech.Domain.Common;
using UTech.Domain.Identity;

namespace UTech.Application.Features.Cash;

public sealed record RecordCashMovementCommand(
    CashMovementType Type,
    long AmountAr,
    string Reason);

public sealed class RecordCashMovementHandler(
    ICashSessionStore store,
    IAuthorizationService authorizationService,
    ICurrentUser currentUser,
    IBusinessClock businessClock)
{
    public async Task<Result> ExecuteAsync(
        RecordCashMovementCommand command,
        CancellationToken cancellationToken)
    {
        var authorization = authorizationService.Ensure(Permission.ManageCashSession);
        if (!authorization.IsSuccess)
        {
            return authorization;
        }

        var reason = command.Reason?.Trim() ?? string.Empty;
        if (!Enum.IsDefined(command.Type)
            || command.AmountAr <= 0
            || reason.Length is < 5 or > 250)
        {
            return Result.Failure(new Error(
                "Cash.Movement.Invalid",
                "Le montant doit être supérieur à zéro et le motif comporter de 5 à 250 caractères."));
        }

        var outcome = await store.RecordMovementAsync(
            command.Type,
            command.AmountAr,
            reason,
            currentUser.Id,
            businessClock.UtcNow,
            cancellationToken);
        return outcome switch
        {
            CashMovementRecordOutcome.Succeeded => Result.Success(),
            CashMovementRecordOutcome.NoOpenSession => Result.Failure(new Error(
                "Cash.Movement.NoOpenSession",
                "Un mouvement ne peut être enregistré que sur une session de caisse ouverte.")),
            CashMovementRecordOutcome.Invalid => Result.Failure(new Error(
                "Cash.Movement.Invalid",
                "Le montant ou le motif du mouvement est invalide.")),
            _ => throw new InvalidOperationException("Unknown cash movement record outcome.")
        };
    }
}
