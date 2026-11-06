using UTech.Application.Abstractions;
using UTech.Domain.Cash;
using UTech.Domain.Common;
using UTech.Domain.Identity;

namespace UTech.Application.Features.Cash;

public sealed record CloseCashSessionCommand(
    IReadOnlyCollection<CashDenominationCount> DenominationCounts,
    long FloatLeftAr,
    string VarianceReason);

public sealed record CashSessionCloseResult(
    CashDueSummary Summary,
    CashRemittanceSlip RemittanceSlip,
    Error? BackupError);

public sealed class CloseCashSessionHandler(
    ICashSessionStore store,
    ICashSessionBackup cashSessionBackup,
    IAuthorizationService authorizationService,
    ICurrentUser currentUser,
    IBusinessClock businessClock)
{
    public async Task<Result<CashSessionCloseSnapshot?>> GetSnapshotAsync(
        CancellationToken cancellationToken)
    {
        var authorization = authorizationService.Ensure(Permission.ManageCashSession);
        return authorization.IsSuccess
            ? Result<CashSessionCloseSnapshot?>.Success(
                await store.GetCloseSnapshotAsync(cancellationToken))
            : Result<CashSessionCloseSnapshot?>.Failure(authorization.Error);
    }

    public async Task<Result<CashDueSummary>> GetPreviewAsync(
        IReadOnlyCollection<CashDenominationCount> denominationCounts,
        long floatLeftAr,
        CancellationToken cancellationToken)
    {
        var authorization = authorizationService.Ensure(Permission.ManageCashSession);
        if (!authorization.IsSuccess)
        {
            return Result<CashDueSummary>.Failure(authorization.Error);
        }

        var snapshot = await store.GetCloseSnapshotAsync(cancellationToken);
        if (snapshot is null)
        {
            return Failure("Cash.Session.NotOpen", "Aucune session de caisse n'est ouverte.");
        }

        long countedCashAr;
        try
        {
            countedCashAr = CashDenominationCalculator.CalculateTotal(denominationCounts);
        }
        catch (ArgumentException)
        {
            return Failure(
                "Cash.Session.InvalidDenominationCount",
                "Le décompte des billets est invalide.");
        }

        try
        {
            return Result<CashDueSummary>.Success(CashDueCalculator.Calculate(
                snapshot.OpeningFloatAr,
                snapshot.Payments,
                snapshot.CashMovementsAr,
                countedCashAr,
                floatLeftAr));
        }
        catch (ArgumentOutOfRangeException)
        {
            return Failure(
                "Cash.Session.InvalidAmounts",
                "Les montants comptés et le fond laissé sont invalides.");
        }
    }

    public async Task<Result<CashSessionCloseResult>> ExecuteAsync(
        CloseCashSessionCommand command,
        CancellationToken cancellationToken)
    {
        var authorization = authorizationService.Ensure(Permission.ManageCashSession);
        if (!authorization.IsSuccess)
        {
            return Result<CashSessionCloseResult>.Failure(authorization.Error);
        }

        long countedCashAr;
        try
        {
            countedCashAr = CashDenominationCalculator.CalculateTotal(command.DenominationCounts);
        }
        catch (ArgumentException)
        {
            return CloseFailure(
                "Cash.Session.InvalidDenominationCount",
                "Le décompte des billets est invalide.");
        }

        if (command.FloatLeftAr < 0
            || command.FloatLeftAr > countedCashAr)
        {
            return CloseFailure(
                "Cash.Session.InvalidAmounts",
                "Les montants comptés et le fond laissé sont invalides.");
        }

        var result = await store.CloseAsync(
            countedCashAr,
            command.FloatLeftAr,
            command.VarianceReason.Trim(),
            currentUser.Id,
            businessClock.UtcNow,
            cancellationToken);
        return result.Outcome switch
        {
            CashSessionCloseOutcome.Succeeded => await CreateCloseResultAsync(
                result.Summary!,
                command.VarianceReason,
                cancellationToken),
            CashSessionCloseOutcome.NoOpenSession => CloseFailure(
                "Cash.Session.NotOpen", "Aucune session de caisse n'est ouverte."),
            CashSessionCloseOutcome.InvalidAmounts => CloseFailure(
                "Cash.Session.InvalidAmounts",
                "Les montants comptés et le fond laissé sont invalides."),
            CashSessionCloseOutcome.VarianceReasonRequired => CloseFailure(
                "Cash.Session.VarianceReasonRequired",
                "Un motif d'au moins cinq caractères est obligatoire pour expliquer l'écart."),
            _ => throw new InvalidOperationException("Unknown cash session close outcome.")
        };
    }

    private async Task<Result<CashSessionCloseResult>> CreateCloseResultAsync(
        CashDueSummary summary,
        string varianceReason,
        CancellationToken cancellationToken)
    {
        var backup = await cashSessionBackup.CreateAfterCloseAsync(cancellationToken);
        return Result<CashSessionCloseResult>.Success(
            new CashSessionCloseResult(
                summary,
                CashRemittanceSlipBuilder.Build(summary, varianceReason),
                backup.IsSuccess ? null : backup.Error));
    }

    private static Result<CashDueSummary> Failure(string code, string message) =>
        Result<CashDueSummary>.Failure(new Error(code, message));

    private static Result<CashSessionCloseResult> CloseFailure(string code, string message) =>
        Result<CashSessionCloseResult>.Failure(new Error(code, message));
}
