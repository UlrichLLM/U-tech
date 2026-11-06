namespace UTech.Domain.Sales;

public sealed record PaymentAllocationInput(
    long PaymentMethodId,
    bool IsCash,
    bool RequiresReference,
    bool IsActive,
    long AmountAr,
    long? TenderedAr,
    string? Reference);

public sealed record AllocatedPayment(
    long PaymentMethodId,
    long AmountAr,
    long? TenderedAr,
    long ChangeAr,
    string? Reference);

public sealed record PaymentAllocationSummary(
    IReadOnlyList<AllocatedPayment> Payments,
    long SumAllocatedAriary);
