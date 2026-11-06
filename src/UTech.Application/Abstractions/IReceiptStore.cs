using UTech.Application.Features.Printing;

namespace UTech.Application.Abstractions;

public interface IReceiptStore
{
    public Task<ReceiptPrintData?> GetAsync(
        long saleId,
        long actorUserId,
        bool isOwner,
        CancellationToken cancellationToken,
        bool isDuplicate = false);

    public Task RecordReprintAsync(
        long saleId,
        long actorUserId,
        CancellationToken cancellationToken);
}
