namespace UTech.Infrastructure.Persistence.Entities;

public sealed class PaymentRecord
{
    public long Id { get; set; }

    public long SaleId { get; set; }

    public long PaymentMethodId { get; set; }

    public long AmountAr { get; set; }

    public long? TenderedAr { get; set; }

    public long ChangeAr { get; set; }

    public string? Reference { get; set; }
}
