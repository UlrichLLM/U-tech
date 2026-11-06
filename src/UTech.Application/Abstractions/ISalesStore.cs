using UTech.Application.Features.Sales;

namespace UTech.Application.Abstractions;

public interface ISalesStore
{
    public Task<IReadOnlyList<PaymentMethodOption>> GetActivePaymentMethodsAsync(
        CancellationToken cancellationToken);

    public Task<CheckoutSnapshot> GetCheckoutSnapshotAsync(
        IReadOnlyCollection<long> variantIds,
        IReadOnlyCollection<long> paymentMethodIds,
        CancellationToken cancellationToken);

    public Task<(CompleteSaleSaveOutcome Outcome, CompletedSale? Sale)> CompleteSaleAsync(
        CompleteSaleCommit commit,
        CancellationToken cancellationToken);

    public Task<SaleCancellationOutcome> CancelAsync(
        SaleCancellationCommand command,
        long actorUserId,
        DateTime cancelledAtUtc,
        DateOnly businessDate,
        CancellationToken cancellationToken);

    public Task<PagedSalesHistory> GetHistoryAsync(
        SalesHistoryQuery query,
        CancellationToken cancellationToken);

    public Task<SaleHistoryDetail?> GetDetailAsync(
        long saleId,
        CancellationToken cancellationToken);
}
