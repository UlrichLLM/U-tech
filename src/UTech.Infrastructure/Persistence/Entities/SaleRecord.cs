namespace UTech.Infrastructure.Persistence.Entities;

public sealed class SaleRecord
{
    public long Id { get; set; }

    public required string TicketNumber { get; set; }

    public long CashSessionId { get; set; }

    public long SoldByUserId { get; set; }

    public DateTime CreatedAtUtc { get; set; }

    public DateOnly BusinessDate { get; set; }

    public long SubtotalAr { get; set; }

    public long DiscountAr { get; set; }

    public long TotalAr { get; set; }

    public required string Status { get; set; }
}
