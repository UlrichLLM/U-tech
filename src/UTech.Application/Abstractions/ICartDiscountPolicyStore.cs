namespace UTech.Application.Abstractions;

public interface ICartDiscountPolicyStore
{
    public Task<int> GetMaximumSellerDiscountBasisPointsAsync(CancellationToken cancellationToken);
}
