using Shouldly;
using UTech.Application.Abstractions;
using UTech.Application.Authorization;
using UTech.Application.Features.Identity;
using UTech.Application.Security;
using UTech.Domain.Identity;

namespace UTech.Application.Tests.Identity;

public sealed class UserManagementTests
{
    private static readonly DateTime NowUtc = new(2026, 11, 3, 8, 0, 0, DateTimeKind.Utc);

    [Fact]
    public async Task CreateUser_WhenOwnerAuthorized_CreatesAccount()
    {
        var store = new MemoryIdentityStore();
        var hasher = new TestPasswordHasher();
        var handler = new CreateUserHandler(
            store,
            hasher,
            new AuthorizationService(new TestCurrentUser(10, Role.Owner)),
            new TestCurrentUser(10, Role.Owner),
            new TestClock(NowUtc));

        var result = await handler.ExecuteAsync(
            new CreateUserCommand(" seller ", " Vendeur ", Role.Seller, "motdepasse"),
            TestContext.Current.CancellationToken);

        result.IsSuccess.ShouldBeTrue();
        store.CreatedUser!.Username.ShouldBe("seller");
        store.CreatedUser.DisplayName.ShouldBe("Vendeur");
        store.CreatedUser.Role.ShouldBe(Role.Seller);
        store.CreatedUser.PasswordHash.Hash.ShouldBe("hashed:motdepasse");
    }

    [Fact]
    public async Task CreateUser_WhenSellerAttemptsManagement_IsForbidden()
    {
        var store = new MemoryIdentityStore();
        var seller = new TestCurrentUser(10, Role.Seller, mustChangePassword: true);
        var handler = new CreateUserHandler(
            store,
            new TestPasswordHasher(),
            new AuthorizationService(seller),
            seller,
            new TestClock(NowUtc));

        var result = await handler.ExecuteAsync(
            new CreateUserCommand("seller2", "Vendeur 2", Role.Seller, "motdepasse"),
            TestContext.Current.CancellationToken);

        result.IsSuccess.ShouldBeFalse();
        result.Error.Code.ShouldBe("Auth.Forbidden");
        store.CreatedUser.ShouldBeNull();
    }

    [Fact]
    public async Task ListUsers_WhenSellerAttemptsManagement_IsForbidden()
    {
        var store = new MemoryIdentityStore();
        var seller = new TestCurrentUser(10, Role.Seller);
        var handler = new ListUsersHandler(store, new AuthorizationService(seller));

        var result = await handler.ExecuteAsync(TestContext.Current.CancellationToken);

        result.IsSuccess.ShouldBeFalse();
        result.Error.Code.ShouldBe("Auth.Forbidden");
    }

    [Fact]
    public async Task DeactivateUser_WhenLastActiveOwner_ReturnsBR60Error()
    {
        var store = new MemoryIdentityStore
        {
            DeactivateResult = UserChangeOutcome.LastActiveOwner
        };
        var handler = new DeactivateUserHandler(
            store,
            new AuthorizationService(new TestCurrentUser(10, Role.Owner)),
            new TestCurrentUser(10, Role.Owner),
            new TestClock(NowUtc));

        var result = await handler.ExecuteAsync(
            new DeactivateUserCommand(20),
            TestContext.Current.CancellationToken);

        result.IsSuccess.ShouldBeFalse();
        result.Error.Code.ShouldBe("Identity.LastActiveOwner");
    }

    [Fact]
    public async Task ChangeUserRole_WhenDemotingLastActiveOwner_ReturnsBR60Error()
    {
        var store = new MemoryIdentityStore
        {
            ChangeRoleResult = UserChangeOutcome.LastActiveOwner
        };
        var handler = new ChangeUserRoleHandler(
            store,
            new AuthorizationService(new TestCurrentUser(10, Role.Owner)),
            new TestCurrentUser(10, Role.Owner),
            new TestClock(NowUtc));

        var result = await handler.ExecuteAsync(
            new ChangeUserRoleCommand(20, Role.Seller),
            TestContext.Current.CancellationToken);

        result.IsSuccess.ShouldBeFalse();
        result.Error.Code.ShouldBe("Identity.LastActiveOwner");
    }

    [Fact]
    public async Task ResetUserPassword_WhenAuthorized_StoresTemporaryPasswordAndRequiresChange()
    {
        var store = new MemoryIdentityStore();
        var handler = new ResetUserPasswordHandler(
            store,
            new TestPasswordHasher(),
            new AuthorizationService(new TestCurrentUser(10, Role.Owner)),
            new TestCurrentUser(10, Role.Owner),
            new TestClock(NowUtc));

        var result = await handler.ExecuteAsync(
            new ResetUserPasswordCommand(20, "temporaire"),
            TestContext.Current.CancellationToken);

        result.IsSuccess.ShouldBeTrue();
        store.UpdatedPasswordHash!.Hash.ShouldBe("hashed:temporaire");
        store.PasswordChangeRequired.ShouldBeTrue();
    }

    [Fact]
    public async Task CompletePasswordChange_WhenPasswordTooShort_DoesNotUpdateStore()
    {
        var store = new MemoryIdentityStore();
        var seller = new TestCurrentUser(10, Role.Seller, mustChangePassword: true);
        var handler = new CompletePasswordChangeHandler(
            store,
            new TestPasswordHasher(),
            new AuthorizationService(seller),
            seller,
            new TestClock(NowUtc));

        var result = await handler.ExecuteAsync(
            new CompletePasswordChangeCommand("court"),
            TestContext.Current.CancellationToken);

        result.IsSuccess.ShouldBeFalse();
        result.Error.Code.ShouldBe("Auth.PasswordTooShort");
        store.UpdatedPasswordHash.ShouldBeNull();
    }

    [Fact]
    public async Task CompletePasswordChange_WhenRequired_ClearsMustChangePassword()
    {
        var store = new MemoryIdentityStore();
        var seller = new TestCurrentUser(10, Role.Seller, mustChangePassword: true);
        var handler = new CompletePasswordChangeHandler(
            store,
            new TestPasswordHasher(),
            new AuthorizationService(seller),
            seller,
            new TestClock(NowUtc));

        var result = await handler.ExecuteAsync(
            new CompletePasswordChangeCommand("nouveaumdp"),
            TestContext.Current.CancellationToken);

        result.IsSuccess.ShouldBeTrue();
        store.PasswordChangeRequired.ShouldBeFalse();
        store.UpdatedPasswordHash!.Hash.ShouldBe("hashed:nouveaumdp");
    }

    [Fact]
    public async Task CompletePasswordChange_WhenNotRequired_IsRejected()
    {
        var store = new MemoryIdentityStore();
        var seller = new TestCurrentUser(10, Role.Seller);
        var handler = new CompletePasswordChangeHandler(
            store,
            new TestPasswordHasher(),
            new AuthorizationService(seller),
            seller,
            new TestClock(NowUtc));

        var result = await handler.ExecuteAsync(
            new CompletePasswordChangeCommand("nouveaumdp"),
            TestContext.Current.CancellationToken);

        result.IsSuccess.ShouldBeFalse();
        result.Error.Code.ShouldBe("Identity.PasswordChangeNotRequired");
        store.UpdatedPasswordHash.ShouldBeNull();
    }

    private sealed class MemoryIdentityStore : IIdentityStore
    {
        public User? CreatedUser { get; private set; }

        public PasswordHash? UpdatedPasswordHash { get; private set; }

        public bool PasswordChangeRequired { get; private set; }

        public UserChangeOutcome DeactivateResult { get; init; } = UserChangeOutcome.Succeeded;

        public UserChangeOutcome ChangeRoleResult { get; init; } = UserChangeOutcome.Succeeded;

        public Task<bool> HasUsersAsync(CancellationToken cancellationToken) => Task.FromResult(true);

        public Task<string?> GetShopNameAsync(CancellationToken cancellationToken) =>
            Task.FromResult<string?>(null);

        public Task<User?> FindByUsernameAsync(string username, CancellationToken cancellationToken) =>
            Task.FromResult<User?>(null);

        public Task<bool> CreateInitialOwnerAsync(
            User owner,
            ShopProfile shopProfile,
            CancellationToken cancellationToken) => Task.FromResult(false);

        public Task RecordSignInAttemptAsync(
            User? user,
            bool succeeded,
            DateTime atUtc,
            CancellationToken cancellationToken) => Task.CompletedTask;

        public Task<IReadOnlyList<UserSummary>> ListUsersAsync(CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<UserSummary>>([]);

        public Task<UserChangeOutcome> CreateUserAsync(
            User user,
            long actorUserId,
            CancellationToken cancellationToken)
        {
            CreatedUser = user;
            return Task.FromResult(UserChangeOutcome.Succeeded);
        }

        public Task<UserChangeOutcome> DeactivateUserAsync(
            long userId,
            long actorUserId,
            DateTime atUtc,
            CancellationToken cancellationToken) => Task.FromResult(DeactivateResult);

        public Task<UserChangeOutcome> ChangeUserRoleAsync(
            long userId,
            Role role,
            long actorUserId,
            DateTime atUtc,
            CancellationToken cancellationToken) => Task.FromResult(ChangeRoleResult);

        public Task<UserChangeOutcome> ResetUserPasswordAsync(
            long userId,
            PasswordHash passwordHash,
            long actorUserId,
            DateTime atUtc,
            CancellationToken cancellationToken)
        {
            UpdatedPasswordHash = passwordHash;
            PasswordChangeRequired = true;
            return Task.FromResult(UserChangeOutcome.Succeeded);
        }

        public Task<UserChangeOutcome> CompletePasswordChangeAsync(
            long userId,
            PasswordHash passwordHash,
            DateTime atUtc,
            CancellationToken cancellationToken)
        {
            UpdatedPasswordHash = passwordHash;
            PasswordChangeRequired = false;
            return Task.FromResult(UserChangeOutcome.Succeeded);
        }
    }

    private sealed class TestPasswordHasher : IPasswordHasher
    {
        public PasswordHash Hash(string password) => new($"hashed:{password}", "salt", 600_000);

        public bool Verify(string password, PasswordHash hash) => password == hash.Hash;
    }

    private sealed class TestCurrentUser(long id, Role role, bool mustChangePassword = false) : ICurrentUser
    {
        public long Id { get; } = id;

        public Role Role { get; } = role;

        public bool MustChangePassword { get; } = mustChangePassword;
    }

    private sealed class TestClock(DateTime utcNow) : IBusinessClock
    {
        public DateTime UtcNow { get; } = utcNow;

        public DateOnly Today => DateOnly.FromDateTime(UtcNow);

        public DateOnly ToBusinessDate(DateTime utc) => DateOnly.FromDateTime(utc);
    }
}
