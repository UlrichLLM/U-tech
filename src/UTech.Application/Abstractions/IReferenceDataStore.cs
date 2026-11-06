using UTech.Application.Features.ReferenceData;

namespace UTech.Application.Abstractions;

public interface IReferenceDataStore
{
    public Task<ReferenceDataSnapshot> ListAsync(CancellationToken cancellationToken);

    public Task<ReferenceDataSaveOutcome> SaveCategoryAsync(
        CategoryReference category,
        long actorUserId,
        DateTime atUtc,
        CancellationToken cancellationToken);

    public Task<ReferenceDataSaveOutcome> SaveSizeAsync(
        SizeReference size,
        long actorUserId,
        DateTime atUtc,
        CancellationToken cancellationToken);

    public Task<ReferenceDataSaveOutcome> SaveColorAsync(
        ColorReference color,
        long actorUserId,
        DateTime atUtc,
        CancellationToken cancellationToken);

    public Task<ReferenceDataSaveOutcome> SavePaymentMethodAsync(
        PaymentMethodReference paymentMethod,
        long actorUserId,
        DateTime atUtc,
        CancellationToken cancellationToken);
}
