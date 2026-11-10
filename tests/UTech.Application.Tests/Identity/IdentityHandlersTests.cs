using Shouldly;
using UTech.Application.Abstractions;
using UTech.Application.Features.Identity;
using UTech.Application.Security;
using UTech.Domain.Common;
using UTech.Domain.Identity;

namespace UTech.Application.Tests.Identity;

public sealed class IdentityHandlersTests
{
    private static readonly DateTime NowUtc = new(2026, 11, 3, 8, 0, 0, DateTimeKind.Utc);

    [Fact]
    public async Task SetupOwner_WhenNoUsers_CreatesOwnerAndShopProfile()
    {
        var store = new MemoryIdentityStore();
        var handler = new SetupOwnerHandler(store, new TestPasswordHasher(), new TestClock(NowUtc));

        var result = await handler.ExecuteAsync(
            new SetupOwnerCommand("Boutique U", "owner", "Propriétaire", "motdepasse", "motdepasse"),
            TestContext.Current.CancellationToken);

        result.IsSuccess.ShouldBeTrue();
        store.Users.Single().Role.ShouldBe(Role.Owner);
        store.ShopProfile!.ShopName.ShouldBe("Boutique U");
    }

    [Fact]
    public async Task SetupOwner_WhenPasswordTooShort_DoesNotCreateOwner()
    {
        var store = new MemoryIdentityStore();
        var handler = new SetupOwnerHandler(store, new TestPasswordHasher(), new TestClock(NowUtc));

        var result = await handler.ExecuteAsync(
            new SetupOwnerCommand("Boutique U", "owner", "Propriétaire", "court", "court"),
            TestContext.Current.CancellationToken);

        result.IsSuccess.ShouldBeFalse();
        store.Users.ShouldBeEmpty();
    }

    [Fact]
    public async Task SetupOwner_WhenPasswordsDoNotMatch_DoesNotCreateOwner()
    {
        var store = new MemoryIdentityStore();
        var handler = new SetupOwnerHandler(store, new TestPasswordHasher(), new TestClock(NowUtc));

        var result = await handler.ExecuteAsync(
            new SetupOwnerCommand("Boutique U", "owner", "Propriétaire", "motdepasse", "différent"),
            TestContext.Current.CancellationToken);

        result.IsSuccess.ShouldBeFalse();
        result.Error.Code.ShouldBe("Setup.PasswordMismatch");
        store.Users.ShouldBeEmpty();
    }

    [Fact]
    public async Task SetupOwner_WhenShopFieldExceedsLimit_DoesNotCreateOwner()
    {
        var store = new MemoryIdentityStore();
        var handler = new SetupOwnerHandler(store, new TestPasswordHasher(), new TestClock(NowUtc));

        var result = await handler.ExecuteAsync(
            new SetupOwnerCommand(
                "Boutique U",
                "owner",
                "Propriétaire",
                "motdepasse",
                "motdepasse",
                Address: new string('A', 241)),
            TestContext.Current.CancellationToken);

        result.IsSuccess.ShouldBeFalse();
        result.Error.Code.ShouldBe("Setup.InvalidShopDetails");
        store.Users.ShouldBeEmpty();
    }

    [Fact]
    public async Task SetupOwner_WhenUsernameIsMissing_DoesNotCreateOwner()
    {
        var store = new MemoryIdentityStore();
        var handler = new SetupOwnerHandler(store, new TestPasswordHasher(), new TestClock(NowUtc));

        var result = await handler.ExecuteAsync(
            new SetupOwnerCommand("Boutique U", " ", "Propriétaire", "motdepasse", "motdepasse"),
            TestContext.Current.CancellationToken);

        result.IsSuccess.ShouldBeFalse();
        store.Users.ShouldBeEmpty();
    }

    [Fact]
    public async Task SetupOwner_WhenAlreadyConfigured_RejectsSecondOwner()
    {
        var store = new MemoryIdentityStore();
        var handler = new SetupOwnerHandler(store, new TestPasswordHasher(), new TestClock(NowUtc));
        var command = new SetupOwnerCommand(
            "Boutique U",
            "owner",
            "Propriétaire",
            "motdepasse",
            "motdepasse");
        (await handler.ExecuteAsync(command, TestContext.Current.CancellationToken)).IsSuccess.ShouldBeTrue();

        var result = await handler.ExecuteAsync(
            new SetupOwnerCommand(
                "Autre boutique",
                "owner2",
                "Autre propriétaire",
                "motdepasse",
                "motdepasse"),
            TestContext.Current.CancellationToken);

        result.IsSuccess.ShouldBeFalse();
        store.Users.Count.ShouldBe(1);
        store.ShopProfile!.ShopName.ShouldBe("Boutique U");
    }

    [Fact]
    public async Task SignIn_WithValidCredentials_ReturnsActiveUser()
    {
        var store = new MemoryIdentityStore();
        var hasher = new TestPasswordHasher();
        var user = User.Create(
            "owner",
            "Propriétaire",
            Role.Owner,
            hasher.Hash("motdepasse"),
            NowUtc).Value;
        store.Add(user);
        var handler = new SignInHandler(store, hasher, new TestClock(NowUtc));

        var result = await handler.ExecuteAsync(
            new SignInCommand("owner", "motdepasse"),
            TestContext.Current.CancellationToken);

        result.IsSuccess.ShouldBeTrue();
        result.Value.Role.ShouldBe(Role.Owner);
    }

    [Fact]
    public async Task SignIn_WithDeactivatedUser_RejectsCredentials()
    {
        var store = new MemoryIdentityStore();
        var hasher = new TestPasswordHasher();
        var user = User.Create(
            "seller",
            "Vendeur",
            Role.Seller,
            hasher.Hash("motdepasse"),
            NowUtc).Value;
        user.Deactivate();
        store.Add(user);
        var handler = new SignInHandler(store, hasher, new TestClock(NowUtc));

        var result = await handler.ExecuteAsync(
            new SignInCommand("seller", "motdepasse"),
            TestContext.Current.CancellationToken);

        result.IsSuccess.ShouldBeFalse();
        result.Error.Code.ShouldBe("Auth.Inactive");
        store.SignInAttempts.ShouldBe([(user.Id, false)]);
    }

    [Fact]
    public async Task SignIn_AfterFifthInvalidPassword_LocksForOneMinute()
    {
        var store = new MemoryIdentityStore();
        var hasher = new TestPasswordHasher();
        store.Add(User.Create(
            "owner",
            "Propriétaire",
            Role.Owner,
            hasher.Hash("motdepasse"),
            NowUtc).Value);
        var handler = new SignInHandler(store, hasher, new TestClock(NowUtc));

        for (var attempt = 0; attempt < 5; attempt++)
        {
            await handler.ExecuteAsync(
                new SignInCommand("owner", "incorrect"),
                TestContext.Current.CancellationToken);
        }

        store.Users.Single().LockedUntilUtc.ShouldBe(NowUtc.AddMinutes(1));
        var result = await handler.ExecuteAsync(
            new SignInCommand("owner", "motdepasse"),
            TestContext.Current.CancellationToken);
        result.IsSuccess.ShouldBeFalse();
        result.Error.Code.ShouldBe("Auth.Locked");
        result.Error.Message.ShouldBe("1");
        store.SignInAttempts.Count.ShouldBe(6);
        store.SignInAttempts.ShouldAllBe(attempt => !attempt.Succeeded);
    }

    [Fact]
    public async Task SignIn_WithUnknownUsername_ReturnsSameCredentialError()
    {
        var store = new MemoryIdentityStore();
        var handler = new SignInHandler(store, new TestPasswordHasher(), new TestClock(NowUtc));

        var result = await handler.ExecuteAsync(
            new SignInCommand("absent", "motdepasse"),
            TestContext.Current.CancellationToken);

        result.IsSuccess.ShouldBeFalse();
        result.Error.Code.ShouldBe("Auth.InvalidCredentials");
        store.SignInAttempts.ShouldBe([(null, false)]);
    }

    [Fact]
    public async Task SignIn_WithEmptyCredentials_AuditsFailureWithoutLookingUpUser()
    {
        var store = new MemoryIdentityStore();
        var handler = new SignInHandler(store, new TestPasswordHasher(), new TestClock(NowUtc));

        var result = await handler.ExecuteAsync(
            new SignInCommand(" ", string.Empty),
            TestContext.Current.CancellationToken);

        result.IsSuccess.ShouldBeFalse();
        result.Error.Code.ShouldBe("Auth.InvalidCredentials");
        store.SignInAttempts.ShouldBe([(null, false)]);
    }

    [Fact]
    public async Task ResetApplication_WithOwnerPassword_ResetsApplication()
    {
        var store = new MemoryIdentityStore();
        var owner = User.Create(
            "owner",
            "Propriétaire",
            Role.Owner,
            new PasswordHash("secret", "salt", 600_000),
            NowUtc).Value;
        store.Add(owner);
        var session = new UserSession();
        session.SignIn(new AuthenticatedUser(owner.Id, owner.Username, owner.DisplayName, owner.Role, false));
        var resetService = new RecordingApplicationResetService();
        var handler = CreateResetApplicationHandler(store, session, resetService);

        var result = await handler.ExecuteAsync(
            new ResetApplicationCommand("secret"),
            TestContext.Current.CancellationToken);

        result.IsSuccess.ShouldBeTrue();
        resetService.ResetCount.ShouldBe(1);
        store.SignInAttempts.ShouldBe([(owner.Id, true)]);
    }

    [Fact]
    public async Task ResetApplication_WithInvalidPassword_DoesNotResetApplication()
    {
        var store = new MemoryIdentityStore();
        var owner = User.Create(
            "owner",
            "Propriétaire",
            Role.Owner,
            new PasswordHash("secret", "salt", 600_000),
            NowUtc).Value;
        store.Add(owner);
        var session = new UserSession();
        session.SignIn(new AuthenticatedUser(owner.Id, owner.Username, owner.DisplayName, owner.Role, false));
        var resetService = new RecordingApplicationResetService();
        var handler = CreateResetApplicationHandler(store, session, resetService);

        var result = await handler.ExecuteAsync(
            new ResetApplicationCommand("incorrect"),
            TestContext.Current.CancellationToken);

        result.IsSuccess.ShouldBeFalse();
        result.Error.Code.ShouldBe("Auth.InvalidCredentials");
        resetService.ResetCount.ShouldBe(0);
        store.SignInAttempts.ShouldBe([(owner.Id, false)]);
    }

    [Fact]
    public async Task ResetApplication_WhenCurrentUserIsSeller_DoesNotResetApplication()
    {
        var store = new MemoryIdentityStore();
        var seller = User.Create(
            "seller",
            "Vendeur",
            Role.Seller,
            new PasswordHash("secret", "salt", 600_000),
            NowUtc).Value;
        store.Add(seller);
        var session = new UserSession();
        session.SignIn(new AuthenticatedUser(seller.Id, seller.Username, seller.DisplayName, seller.Role, false));
        var resetService = new RecordingApplicationResetService();
        var handler = CreateResetApplicationHandler(store, session, resetService);

        var result = await handler.ExecuteAsync(
            new ResetApplicationCommand("secret"),
            TestContext.Current.CancellationToken);

        result.IsSuccess.ShouldBeFalse();
        resetService.ResetCount.ShouldBe(0);
    }

    private static ResetApplicationHandler CreateResetApplicationHandler(
        MemoryIdentityStore store,
        UserSession session,
        RecordingApplicationResetService resetService) =>
        new(
            session,
            new SignInHandler(store, new TestPasswordHasher(), new TestClock(NowUtc)),
            resetService);

    private sealed class MemoryIdentityStore : IIdentityStore
    {
        private readonly List<User> _users = [];

        public List<User> Users => _users;

        public List<(long? UserId, bool Succeeded)> SignInAttempts { get; } = [];

        public ShopProfile? ShopProfile { get; private set; }

        public Task<bool> HasUsersAsync(CancellationToken cancellationToken) =>
            Task.FromResult(_users.Count > 0);

        public Task<string?> GetShopNameAsync(CancellationToken cancellationToken) =>
            Task.FromResult(ShopProfile?.ShopName);

        public Task<User?> FindByUsernameAsync(string username, CancellationToken cancellationToken) =>
            Task.FromResult(_users.SingleOrDefault(user =>
                string.Equals(user.Username, username, StringComparison.OrdinalIgnoreCase)));

        public Task<bool> CreateInitialOwnerAsync(
            User owner,
            ShopProfile shopProfile,
            CancellationToken cancellationToken)
        {
            if (_users.Count > 0)
            {
                return Task.FromResult(false);
            }

            _users.Add(owner);
            ShopProfile = shopProfile;
            return Task.FromResult(true);
        }

        public Task RecordSignInAttemptAsync(
            User? user,
            bool succeeded,
            DateTime atUtc,
            CancellationToken cancellationToken)
        {
            SignInAttempts.Add((user?.Id, succeeded));
            return Task.CompletedTask;
        }

        public Task<IReadOnlyList<UserSummary>> ListUsersAsync(CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<UserSummary>>([]);

        public Task<UserChangeOutcome> CreateUserAsync(
            User user,
            long actorUserId,
            CancellationToken cancellationToken) => Task.FromResult(UserChangeOutcome.Succeeded);

        public Task<UserChangeOutcome> DeactivateUserAsync(
            long userId,
            long actorUserId,
            DateTime atUtc,
            CancellationToken cancellationToken) => Task.FromResult(UserChangeOutcome.Succeeded);

        public Task<UserChangeOutcome> ChangeUserRoleAsync(
            long userId,
            Role role,
            long actorUserId,
            DateTime atUtc,
            CancellationToken cancellationToken) => Task.FromResult(UserChangeOutcome.Succeeded);

        public Task<UserChangeOutcome> ResetUserPasswordAsync(
            long userId,
            PasswordHash passwordHash,
            long actorUserId,
            DateTime atUtc,
            CancellationToken cancellationToken) => Task.FromResult(UserChangeOutcome.Succeeded);

        public Task<UserChangeOutcome> CompletePasswordChangeAsync(
            long userId,
            PasswordHash passwordHash,
            DateTime atUtc,
            CancellationToken cancellationToken) => Task.FromResult(UserChangeOutcome.Succeeded);

        public void Add(User user) => _users.Add(user);
    }

    private sealed class RecordingApplicationResetService : IApplicationResetService
    {
        public int ResetCount { get; private set; }

        public Task<Result<ApplicationResetInfo>> ResetAsync(CancellationToken cancellationToken)
        {
            ResetCount++;
            return Task.FromResult(Result<ApplicationResetInfo>.Success(
                new ApplicationResetInfo("Backups/PreReset_test.bak", false)));
        }
    }

    private sealed class TestPasswordHasher : IPasswordHasher
    {
        public PasswordHash Hash(string password) => new(password, "salt", 600_000);

        public bool Verify(string password, PasswordHash hash) => password == hash.Hash;
    }

    private sealed class TestClock(DateTime utcNow) : IBusinessClock
    {
        public DateTime UtcNow { get; } = utcNow;

        public DateOnly Today => DateOnly.FromDateTime(UtcNow);

        public DateOnly ToBusinessDate(DateTime utc) => DateOnly.FromDateTime(utc);
    }
}
