using UTech.Application.Features.Cash;

namespace UTech.Application.Abstractions;

public interface ICashSessionHistoryStore
{
    public Task<PagedCashSessionHistory> GetHistoryAsync(
        CashSessionHistoryQuery query,
        CancellationToken cancellationToken);
}
