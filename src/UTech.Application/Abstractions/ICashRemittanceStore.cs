using UTech.Application.Features.Cash;

namespace UTech.Application.Abstractions;

public interface ICashRemittanceStore
{
    public Task<IReadOnlyList<PendingCashRemittance>> GetPendingAsync(
        CancellationToken cancellationToken);

    public Task<CashRemittanceConfirmationOutcome> ConfirmReceivedAsync(
        long remittanceId,
        long ownerId,
        DateTime confirmedAtUtc,
        CancellationToken cancellationToken);
}
