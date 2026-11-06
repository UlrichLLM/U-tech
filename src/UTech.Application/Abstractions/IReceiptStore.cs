using UTech.Application.Features.Printing;

namespace UTech.Application.Abstractions;

public interface IReceiptStore
{
    public Task<ReceiptPrintData?> GetAsync(
        long saleId,
        long actorUserId,
        bool isOwner,
        CancellationToken cancellationToken);
}
