using UTech.Application.Abstractions;
using UTech.Domain.Common;
using UTech.Domain.Identity;

namespace UTech.Application.Features.Sales;

public sealed class GetCartDiscountPolicyHandler(
    ICartDiscountPolicyStore store,
    IAuthorizationService authorizationService,
    ICurrentUser currentUser)
{
    public async Task<Result<int>> ExecuteAsync(CancellationToken cancellationToken)
    {
        var authorization = authorizationService.Ensure(Permission.ApplyDiscount);
        if (!authorization.IsSuccess)
        {
            return Result<int>.Failure(authorization.Error);
        }

        if (currentUser.Role == Role.Owner)
        {
            return Result<int>.Success(10_000);
        }

        var maximumDiscount = await store.GetMaximumSellerDiscountBasisPointsAsync(cancellationToken);
        return maximumDiscount is >= 0 and <= 10_000
            ? Result<int>.Success(maximumDiscount)
            : Result<int>.Failure(new Error(
                "Sales.Discount.InvalidLimit",
                "Le plafond de remise configuré est invalide."));
    }
}
