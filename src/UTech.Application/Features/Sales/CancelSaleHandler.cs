using UTech.Application.Abstractions;
using UTech.Domain.Common;
using UTech.Domain.Identity;

namespace UTech.Application.Features.Sales;

public sealed class CancelSaleHandler(
    ISalesStore store,
    IAuthorizationService authorizationService,
    ICurrentUser currentUser,
    IBusinessClock businessClock)
{
    public async Task<Result> ExecuteAsync(
        SaleCancellationCommand command,
        CancellationToken cancellationToken)
    {
        var authorization = authorizationService.Ensure(Permission.CancelSale);
        if (!authorization.IsSuccess)
        {
            return authorization;
        }

        var reason = string.IsNullOrWhiteSpace(command.Reason) ? null : command.Reason.Trim();
        if (command.SaleId <= 0
            || command.RefundPaymentMethodId <= 0
            || reason is null
            || reason.Length is < 5 or > 250)
        {
            return Result.Failure(new Error(
                "Sales.Cancellation.InvalidReason",
                "Le motif d'annulation doit contenir de 5 à 250 caractères."));
        }

        var normalized = command with { Reason = reason };
        var outcome = await store.CancelAsync(
            normalized,
            currentUser.Id,
            businessClock.UtcNow,
            businessClock.Today,
            cancellationToken);
        return outcome switch
        {
            SaleCancellationOutcome.Succeeded => Result.Success(),
            SaleCancellationOutcome.SaleNotFound => Failure(
                "Sales.Cancellation.NotFound", "La vente est introuvable."),
            SaleCancellationOutcome.AlreadyCancelled => Failure(
                "Sales.Cancellation.AlreadyCancelled", "Cette vente est déjà annulée."),
            SaleCancellationOutcome.CashSessionRequired => Failure(
                "Cash.Session.Required", "Ouvrez une session de caisse pour enregistrer le remboursement."),
            SaleCancellationOutcome.RefundMethodUnavailable => Failure(
                "Sales.Payment.MethodInactive", "Le mode de remboursement est désactivé."),
            _ => throw new InvalidOperationException("Unknown sale cancellation outcome.")
        };
    }

    private static Result Failure(string code, string message) =>
        Result.Failure(new Error(code, message));
}
