namespace UTech.Infrastructure.Persistence.Entities;

public sealed class CashSessionRecord
{
    public long Id { get; set; }

    public DateOnly BusinessDate { get; set; }

    public long OpenedByUserId { get; set; }

    public DateTime OpenedAtUtc { get; set; }

    public long OpeningFloatAr { get; set; }

    public DateTime? ClosedAtUtc { get; set; }

    public long? CashCountedAr { get; set; }

    public long? CashExpectedAr { get; set; }

    public long? VarianceAr { get; set; }

    public string? VarianceReason { get; set; }

    public long? FloatLeftAr { get; set; }

    public long? RemittanceAr { get; set; }

    public required string Status { get; set; }
}
