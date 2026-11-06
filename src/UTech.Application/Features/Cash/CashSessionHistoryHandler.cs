using UTech.Application.Abstractions;
using UTech.Domain.Common;
using UTech.Domain.Identity;

namespace UTech.Application.Features.Cash;

public sealed class CashSessionHistoryHandler(
    ICashSessionHistoryStore store,
    IAuthorizationService authorizationService)
{
    private const int MaximumPageSize = 100;

    public async Task<Result<PagedCashSessionHistory>> ListAsync(
        CashSessionHistoryQuery query,
        CancellationToken cancellationToken)
    {
        var authorization = authorizationService.Ensure(Permission.ViewSalesHistory);
        if (!authorization.IsSuccess)
        {
            return Result<PagedCashSessionHistory>.Failure(authorization.Error);
        }

        if (query.PageIndex < 0
            || query.PageSize is < 1 or > MaximumPageSize
            || query.PageIndex > int.MaxValue / query.PageSize
            || query.FromDate > query.ToDate
            || query.OpenedByUserId is <= 0)
        {
            return Result<PagedCashSessionHistory>.Failure(new Error(
                "Cash.SessionHistory.InvalidQuery",
                "Les filtres de l'historique des caisses sont invalides."));
        }

        return Result<PagedCashSessionHistory>.Success(
            await store.GetHistoryAsync(query, cancellationToken));
    }
}
