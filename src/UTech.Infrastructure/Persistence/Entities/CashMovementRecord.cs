namespace UTech.Infrastructure.Persistence.Entities;

public sealed class CashMovementRecord
{
    public long Id { get; set; }

    public long CashSessionId { get; set; }

    public required string Type { get; set; }

    public long AmountAr { get; set; }

    public required string Reason { get; set; }

    public long UserId { get; set; }

    public DateTime CreatedAtUtc { get; set; }

    public long? ReferenceSaleId { get; set; }
}
