using UTech.Application.Features.Invoices;
using UTech.Domain.Common;

namespace UTech.Application.Abstractions;

public interface IInvoicePdfRenderer
{
    public Result<byte[]> Render(InvoiceDocument document);
}
