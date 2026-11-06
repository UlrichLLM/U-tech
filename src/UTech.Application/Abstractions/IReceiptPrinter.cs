using UTech.Application.Features.Printing;
using UTech.Application.Features.Sales;
using UTech.Domain.Common;

namespace UTech.Application.Abstractions;

public interface IReceiptPrinter
{
    public Task<Result> PrintAsync(
        ReceiptDocument document,
        PrinterSettings settings,
        CancellationToken cancellationToken);
}
