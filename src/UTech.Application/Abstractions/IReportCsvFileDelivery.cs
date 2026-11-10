using UTech.Application.Features.Reports;
using UTech.Domain.Common;

namespace UTech.Application.Abstractions;

public interface IReportCsvFileDelivery
{
    public Task<Result> SaveAsync(ReportCsvFile file, CancellationToken cancellationToken);
}
