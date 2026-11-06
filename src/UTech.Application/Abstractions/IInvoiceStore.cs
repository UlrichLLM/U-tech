using UTech.Application.Features.Invoices;
using UTech.Domain.Common;

namespace UTech.Application.Abstractions;

public interface IInvoiceStore
{
    public Task<Result<InvoiceData>> CreateOrGetAsync(
        long saleId,
        InvoiceCustomerDetails customer,
        long actorUserId,
        bool isOwner,
        DateOnly businessDate,
        DateTime issuedAtUtc,
        CancellationToken cancellationToken);
}
