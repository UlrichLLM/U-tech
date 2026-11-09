using UTech.Application.Features.Identity;
using UTech.Domain.Identity;

namespace UTech.Application.Abstractions;

public interface IIdentityStore
{
    public Task<bool> HasUsersAsync(CancellationToken cancellationToken);

    public Task<string?> GetShopNameAsync(CancellationToken cancellationToken);

    public Task<User?> FindByUsernameAsync(string username, CancellationToken cancellationToken);

    public Task<bool> CreateInitialOwnerAsync(
        User owner,
        ShopProfile shopProfile,
        CancellationToken cancellationToken);

    public Task RecordSignInAttemptAsync(
        User? user,
        bool succeeded,
        DateTime atUtc,
        CancellationToken cancellationToken);

    public Task<IReadOnlyList<UserSummary>> ListUsersAsync(CancellationToken cancellationToken);

    public Task<UserChangeOutcome> CreateUserAsync(
        User user,
        long actorUserId,
        CancellationToken cancellationToken);

    public Task<UserChangeOutcome> DeactivateUserAsync(
        long userId,
        long actorUserId,
        DateTime atUtc,
        CancellationToken cancellationToken);

    public Task<UserChangeOutcome> ChangeUserRoleAsync(
        long userId,
        Role role,
        long actorUserId,
        DateTime atUtc,
        CancellationToken cancellationToken);

    public Task<UserChangeOutcome> ResetUserPasswordAsync(
        long userId,
        PasswordHash passwordHash,
        long actorUserId,
        DateTime atUtc,
        CancellationToken cancellationToken);

    public Task<UserChangeOutcome> CompletePasswordChangeAsync(
        long userId,
        PasswordHash passwordHash,
        DateTime atUtc,
        CancellationToken cancellationToken);
}
