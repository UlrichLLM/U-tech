namespace UTech.Application.Abstractions;

public interface INumberSequence
{
    public Task<string> NextTicketNumberAsync(int businessYear, CancellationToken cancellationToken);

    public Task<string> NextInvoiceNumberAsync(int businessYear, CancellationToken cancellationToken);
}
