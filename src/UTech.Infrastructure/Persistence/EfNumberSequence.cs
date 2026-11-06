using UTech.Application.Abstractions;
using UTech.Infrastructure.Persistence.Entities;

namespace UTech.Infrastructure.Persistence;

public sealed class EfNumberSequence(UTechDbContext context) : INumberSequence
{
    public Task<string> NextTicketNumberAsync(int businessYear, CancellationToken cancellationToken) =>
        NextAsync("ticket", businessYear, 6, "T", cancellationToken);

    public Task<string> NextInvoiceNumberAsync(int businessYear, CancellationToken cancellationToken) =>
        NextAsync("invoice", businessYear, 5, "F", cancellationToken);

    private async Task<string> NextAsync(
        string kind,
        int businessYear,
        int digits,
        string prefix,
        CancellationToken cancellationToken)
    {
        if (businessYear is < 1 or > 9999)
        {
            throw new ArgumentOutOfRangeException(nameof(businessYear));
        }

        if (context.Database.CurrentTransaction is null)
        {
            throw new InvalidOperationException("A ticket or invoice number requires an enclosing transaction.");
        }

        var name = $"{kind}:{businessYear}";
        var counter = await context.NumberCounters.FindAsync([name], cancellationToken);
        if (counter is null)
        {
            counter = new NumberCounter { Name = name, Value = 1 };
            context.NumberCounters.Add(counter);
        }
        else
        {
            counter.Value = checked(counter.Value + 1);
        }

        await context.SaveChangesAsync(cancellationToken);
        return $"{prefix}-{businessYear}-{counter.Value.ToString($"D{digits}", System.Globalization.CultureInfo.InvariantCulture)}";
    }
}
