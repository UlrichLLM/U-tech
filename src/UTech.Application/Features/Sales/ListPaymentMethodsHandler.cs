using UTech.Application.Abstractions;
using UTech.Domain.Common;
using UTech.Domain.Identity;

namespace UTech.Application.Features.Sales;

public sealed class ListPaymentMethodsHandler(
    ISalesStore store,
    IAuthorizationService authorizationService)
{
    public async Task<Result<IReadOnlyList<PaymentMethodOption>>> ExecuteAsync(
        CancellationToken cancellationToken)
    {
        var authorization = authorizationService.Ensure(Permission.Sell);
        return authorization.IsSuccess
            ? Result<IReadOnlyList<PaymentMethodOption>>.Success(
                await store.GetActivePaymentMethodsAsync(cancellationToken))
            : Result<IReadOnlyList<PaymentMethodOption>>.Failure(authorization.Error);
    }
}
