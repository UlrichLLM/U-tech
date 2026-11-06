using UTech.Application.Abstractions;
using UTech.Domain.Common;
using UTech.Domain.Identity;

namespace UTech.Application.Features.Identity;

public sealed class ListUsersHandler(
    IIdentityStore identityStore,
    IAuthorizationService authorizationService)
{
    public async Task<Result<IReadOnlyList<UserSummary>>> ExecuteAsync(
        CancellationToken cancellationToken)
    {
        var authorization = authorizationService.Ensure(Permission.ManageUsers);
        if (!authorization.IsSuccess)
        {
            return Result<IReadOnlyList<UserSummary>>.Failure(authorization.Error);
        }

        return Result<IReadOnlyList<UserSummary>>.Success(
            await identityStore.ListUsersAsync(cancellationToken));
    }
}
