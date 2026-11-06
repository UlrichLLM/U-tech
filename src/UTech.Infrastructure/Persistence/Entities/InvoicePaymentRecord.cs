namespace UTech.Infrastructure.Persistence.Entities;

public sealed class InvoicePaymentRecord
{
    public long Id { get; set; }

    public long InvoiceId { get; set; }

    public required string Method { get; set; }

    public long AmountAr { get; set; }
}
