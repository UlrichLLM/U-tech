using UTech.Application.Abstractions;
using UTech.Domain.Common;
using UTech.Domain.Identity;

namespace UTech.Application.Features.Sales;

public sealed class SalesHistoryHandler(
    ISalesStore store,
    IAuthorizationService authorizationService)
{
    private const int MaximumPageSize = 100;

    public async Task<Result<PagedSalesHistory>> ListAsync(
        SalesHistoryQuery query,
        CancellationToken cancellationToken)
    {
        var authorization = authorizationService.Ensure(Permission.ViewSalesHistory);
        if (!authorization.IsSuccess)
        {
            return Result<PagedSalesHistory>.Failure(authorization.Error);
        }

        if (query.PageIndex < 0
            || query.PageSize is < 1 or > MaximumPageSize
            || query.FromDate > query.ToDate
            || query.SoldByUserId is <= 0
            || query.TicketNumber?.Length > 32)
        {
            return Result<PagedSalesHistory>.Failure(new Error(
                "Sales.History.InvalidQuery",
                "Les filtres de l'historique sont invalides."));
        }

        return Result<PagedSalesHistory>.Success(
            await store.GetHistoryAsync(query, cancellationToken));
    }

    public async Task<Result<SaleHistoryDetail>> GetDetailAsync(
        long saleId,
        CancellationToken cancellationToken)
    {
        var authorization = authorizationService.Ensure(Permission.ViewSalesHistory);
        if (!authorization.IsSuccess)
        {
            return Result<SaleHistoryDetail>.Failure(authorization.Error);
        }

        if (saleId <= 0)
        {
            return Result<SaleHistoryDetail>.Failure(new Error(
                "Sales.History.InvalidSale",
                "La vente sélectionnée est invalide."));
        }

        var detail = await store.GetDetailAsync(saleId, cancellationToken);
        return detail is null
            ? Result<SaleHistoryDetail>.Failure(new Error(
                "Sales.History.NotFound",
                "La vente est introuvable."))
            : Result<SaleHistoryDetail>.Success(detail);
    }
}
