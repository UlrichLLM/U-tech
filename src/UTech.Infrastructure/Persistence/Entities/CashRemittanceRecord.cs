namespace UTech.Infrastructure.Persistence.Entities;

public sealed class CashRemittanceRecord
{
    public long Id { get; set; }

    public long CashSessionId { get; set; }

    public long AmountAr { get; set; }

    public long CreatedByUserId { get; set; }

    public DateTime CreatedAtUtc { get; set; }

    public long? ConfirmedByUserId { get; set; }

    public DateTime? ConfirmedAtUtc { get; set; }
}
