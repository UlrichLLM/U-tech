using UTech.Application.Abstractions;
using UTech.Domain.Cash;
using UTech.Domain.Common;
using UTech.Domain.Identity;

namespace UTech.Application.Features.Cash;

public sealed class CashJournalHandler(
    ICashSessionStore store,
    IAuthorizationService authorizationService,
    IBusinessClock businessClock)
{
    public async Task<Result<CashJournalSummary?>> GetCurrentAsync(
        CancellationToken cancellationToken)
    {
        var authorization = authorizationService.Ensure(Permission.ViewCurrentCashJournal);
        if (!authorization.IsSuccess)
        {
            return Result<CashJournalSummary?>.Failure(authorization.Error);
        }

        return Result<CashJournalSummary?>.Success(
            await store.GetCurrentJournalAsync(businessClock.Today, cancellationToken));
    }
}
