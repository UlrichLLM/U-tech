namespace UTech.Infrastructure.Persistence.Entities;

public sealed class SaleCancellationRecord
{
    public long Id { get; set; }

    public long SaleId { get; set; }

    public long CancelledByUserId { get; set; }

    public DateTime CancelledAtUtc { get; set; }

    public DateOnly BusinessDate { get; set; }

    public required string Reason { get; set; }

    public long RefundPaymentMethodId { get; set; }

    public long RefundAr { get; set; }
}
