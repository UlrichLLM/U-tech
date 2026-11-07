using UTech.Domain.Cash;

namespace UTech.Application.Abstractions;

public interface ICashSessionStore
{
    public Task<CashSessionStatus> GetSessionStatusAsync(
        DateOnly businessDate,
        CancellationToken cancellationToken);

    public Task<CashJournalSummary?> GetCurrentJournalAsync(
        DateOnly businessDate,
        CancellationToken cancellationToken);

    public Task<CashSessionOpenOutcome> OpenAsync(
        long openingFloatAr,
        long actorUserId,
        DateTime openedAtUtc,
        DateOnly businessDate,
        CancellationToken cancellationToken);

    public Task<CashSessionCloseSnapshot?> GetCloseSnapshotAsync(
        CancellationToken cancellationToken);

    public Task<(CashSessionCloseOutcome Outcome, CashDueSummary? Summary)> CloseAsync(
        long countedCashAr,
        long floatLeftAr,
        string varianceReason,
        long actorUserId,
        DateTime closedAtUtc,
        CancellationToken cancellationToken);

    public Task<CashMovementRecordOutcome> RecordMovementAsync(
        CashMovementType type,
        long amountAr,
        string reason,
        long actorUserId,
        DateTime createdAtUtc,
        CancellationToken cancellationToken);
}

public enum CashMovementType
{
    Expense,
    Withdrawal,
    Deposit
}

public enum CashMovementRecordOutcome
{
    Succeeded,
    NoOpenSession,
    Invalid
}

public enum CashSessionOpenOutcome
{
    Succeeded,
    AlreadyOpen,
    PreviousSessionRequiresClosure
}

public sealed record CashSessionStatus(
    long? OpenSessionId,
    bool IsOpenForBusinessDate,
    bool RequiresPreviousSessionClosure,
    DateTime? OpenedAtUtc = null,
    long? OpeningFloatAr = null,
    DateOnly? OpenSessionBusinessDate = null);

public sealed record CashSessionCloseSnapshot(
    long SessionId,
    long OpeningFloatAr,
    IReadOnlyList<CashDuePayment> Payments,
    IReadOnlyList<long> CashMovementsAr);

public enum CashSessionCloseOutcome
{
    Succeeded,
    NoOpenSession,
    InvalidAmounts,
    VarianceReasonRequired
}
