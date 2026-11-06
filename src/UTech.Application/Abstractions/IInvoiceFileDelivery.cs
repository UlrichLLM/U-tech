using UTech.Application.Features.Invoices;
using UTech.Domain.Common;

namespace UTech.Application.Abstractions;

public interface IInvoiceFileDelivery
{
    public Task<Result> SaveAndOpenAsync(InvoicePdfFile invoice, CancellationToken cancellationToken);
}
