namespace UTech.Infrastructure.Persistence.Entities;

public sealed class PaymentMethod
{
    public long Id { get; set; }

    public required string Code { get; set; }

    public required string Name { get; set; }

    public bool IsCash { get; set; }

    public bool RequiresReference { get; set; }

    public bool IsActive { get; set; }

    public int SortOrder { get; set; }
}
