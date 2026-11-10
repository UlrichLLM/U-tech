using UTech.Application.Abstractions;
using UTech.Domain.Common;
using UTech.Domain.Identity;

namespace UTech.Application.Features.Reports;

public sealed class GetSalesAnalysisHandler(
    ISalesReportStore store,
    IAuthorizationService authorizationService)
{
    public async Task<Result<SalesAnalysisReport>> ExecuteAsync(
        SalesAnalysisQuery query,
        CancellationToken cancellationToken)
    {
        var authorization = authorizationService.Ensure(Permission.ViewSalesHistory);
        if (!authorization.IsSuccess)
        {
            return Result<SalesAnalysisReport>.Failure(authorization.Error);
        }

        if (query.Period.EndDate < query.Period.StartDate || query.DeadStockDays < 1)
        {
            return Result<SalesAnalysisReport>.Failure(new Error(
                "Reports.Analysis.InvalidQuery",
                "Les critères du rapport sont invalides."));
        }

        return Result<SalesAnalysisReport>.Success(
            await store.GetSalesAnalysisAsync(query, cancellationToken));
    }
}
