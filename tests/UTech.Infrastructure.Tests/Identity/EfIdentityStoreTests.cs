using Microsoft.EntityFrameworkCore;
using Shouldly;
using UTech.Application.Features.Identity;
using UTech.Domain.Identity;
using UTech.Infrastructure.Persistence;
using UTech.Infrastructure.Security;
using UTech.Infrastructure.Tests.Support;

namespace UTech.Infrastructure.Tests.Identity;

public sealed class EfIdentityStoreTests
{
    [Fact]
    public async Task CreateInitialOwnerAsync_SavesOwnerAndShopProfileAtomically()
    {
        await using var database = new SqliteTestDatabase();
        await database.InitializeAsync();
        var passwordHash = new Pbkdf2PasswordHasher().Hash("motdepasse");
        var owner = User.Create(
            "owner",
            "Propriétaire",
            Role.Owner,
            passwordHash,
            new DateTime(2026, 11, 3, 8, 0, 0, DateTimeKind.Utc)).Value;
        var profile = new ShopProfile("Boutique U", "Adresse fictive", null, "NIF-TEST", "STAT-TEST");
        await using (var context = database.CreateContext())
        {
            var store = new EfIdentityStore(context);

            (await store.CreateInitialOwnerAsync(
                owner,
                profile,
                TestContext.Current.CancellationToken)).ShouldBeTrue();
        }

        await using var verificationContext = database.CreateContext();
        var reloaded = await new EfIdentityStore(verificationContext)
            .FindByUsernameAsync("OWNER", TestContext.Current.CancellationToken);

        reloaded.ShouldNotBeNull();
        reloaded.PasswordHash.ShouldBe(passwordHash);
        reloaded.Role.ShouldBe(Role.Owner);
        (await verificationContext.ShopSettings.FindAsync(
            [1],
            TestContext.Current.CancellationToken))!.ShopName.ShouldBe("Boutique U");
        (await new EfIdentityStore(verificationContext)
            .GetShopNameAsync(TestContext.Current.CancellationToken)).ShouldBe("Boutique U");
        (await verificationContext.ShopSettings.FindAsync(
            [1],
            TestContext.Current.CancellationToken))!.Nif.ShouldBe("NIF-TEST");
        var creationAudit = await verificationContext.AuditLogs.SingleAsync(
            TestContext.Current.CancellationToken);
        creationAudit.Action.ShouldBe("UserCreated");
        creationAudit.UserId.ShouldBe(reloaded.Id);
        creationAudit.DetailsJson.ShouldBeNull();
    }

    [Fact]
    public async Task CreateInitialOwnerAsync_WhenOwnerExists_DoesNotChangeShopProfile()
    {
        await using var database = new SqliteTestDatabase();
        await database.InitializeAsync();
        await using var context = database.CreateContext();
        var store = new EfIdentityStore(context);
        var firstOwner = User.Create(
            "owner",
            "Propriétaire",
            Role.Owner,
            new PasswordHash("hash", "salt", 600_000),
            new DateTime(2026, 11, 3, 8, 0, 0, DateTimeKind.Utc)).Value;
        (await store.CreateInitialOwnerAsync(
            firstOwner,
            new ShopProfile("Boutique U", null, null, null, null),
            TestContext.Current.CancellationToken)).ShouldBeTrue();

        var secondOwner = User.Create(
            "owner2",
            "Second propriétaire",
            Role.Owner,
            new PasswordHash("hash2", "salt2", 600_000),
            new DateTime(2026, 11, 3, 8, 0, 0, DateTimeKind.Utc)).Value;
        (await store.CreateInitialOwnerAsync(
            secondOwner,
            new ShopProfile("Autre boutique", null, null, null, null),
            TestContext.Current.CancellationToken)).ShouldBeFalse();
        (await context.Users.CountAsync(TestContext.Current.CancellationToken)).ShouldBe(1);
        (await context.ShopSettings.FindAsync([1], TestContext.Current.CancellationToken))!.ShopName
            .ShouldBe("Boutique U");
    }

    [Fact]
    public async Task RecordSignInAttemptAsync_PersistsLockoutAndAuditsWithoutPassword()
    {
        await using var database = new SqliteTestDatabase();
        await database.InitializeAsync();
        await using var context = database.CreateContext();
        var store = new EfIdentityStore(context);
        var owner = User.Create(
            "owner",
            "Propriétaire",
            Role.Owner,
            new PasswordHash("hash", "salt", 600_000),
            new DateTime(2026, 11, 3, 8, 0, 0, DateTimeKind.Utc)).Value;
        (await store.CreateInitialOwnerAsync(
            owner,
            new ShopProfile("Boutique U", null, null, null, null),
            TestContext.Current.CancellationToken)).ShouldBeTrue();

        var authenticatedUser = await store.FindByUsernameAsync(
            "owner",
            TestContext.Current.CancellationToken);
        authenticatedUser!.RecordFailedSignIn(owner.CreatedAtUtc);
        await store.RecordSignInAttemptAsync(
            authenticatedUser,
            false,
            owner.CreatedAtUtc,
            TestContext.Current.CancellationToken);

        var audit = await context.AuditLogs
            .OrderBy(log => log.Id)
            .LastAsync(TestContext.Current.CancellationToken);
        audit.Action.ShouldBe("SignInFailed");
        audit.UserId.ShouldBe(owner.Id);
        audit.DetailsJson.ShouldBeNull();
        (await context.Users.SingleAsync(TestContext.Current.CancellationToken)).FailedAttempts.ShouldBe(1);
    }

    [Fact]
    public async Task RecordSignInAttemptAsync_ForUnknownUser_AuditsWithoutUsername()
    {
        await using var database = new SqliteTestDatabase();
        await database.InitializeAsync();
        await using var context = database.CreateContext();
        await new EfIdentityStore(context).RecordSignInAttemptAsync(
            null,
            false,
            new DateTime(2026, 11, 3, 8, 0, 0, DateTimeKind.Utc),
            TestContext.Current.CancellationToken);

        var audit = await context.AuditLogs.SingleAsync(TestContext.Current.CancellationToken);
        audit.Action.ShouldBe("SignInFailed");
        audit.UserId.ShouldBeNull();
        audit.EntityId.ShouldBeNull();
        audit.DetailsJson.ShouldBeNull();
    }

    [Fact]
    public async Task CreateUserAsync_CreatesAccountAndAuditEntry()
    {
        await using var database = new SqliteTestDatabase();
        await database.InitializeAsync();
        await using var context = database.CreateContext();
        var store = new EfIdentityStore(context);
        var owner = CreateUser("owner", Role.Owner);
        (await store.CreateInitialOwnerAsync(
            owner,
            new ShopProfile("Boutique U", null, null, null, null),
            TestContext.Current.CancellationToken)).ShouldBeTrue();
        var seller = CreateUser("seller", Role.Seller);

        (await store.CreateUserAsync(seller, owner.Id, TestContext.Current.CancellationToken))
            .ShouldBe(UserChangeOutcome.Succeeded);

        var users = await store.ListUsersAsync(TestContext.Current.CancellationToken);
        users.Count.ShouldBe(2);
        users.ShouldContain(user => user.Username == "seller" && user.Role == Role.Seller);
        var audit = await context.AuditLogs
            .OrderBy(log => log.Id)
            .LastAsync(TestContext.Current.CancellationToken);
        audit.Action.ShouldBe("UserCreated");
        audit.UserId.ShouldBe(owner.Id);
        audit.EntityId.ShouldBe(seller.Id);
        audit.DetailsJson.ShouldBeNull();
    }

    [Fact]
    public async Task CreateUserAsync_WhenUsernameAlreadyExists_ReturnsConflict()
    {
        await using var database = new SqliteTestDatabase();
        await database.InitializeAsync();
        await using var context = database.CreateContext();
        var store = new EfIdentityStore(context);
        var owner = CreateUser("owner", Role.Owner);
        (await store.CreateInitialOwnerAsync(
            owner,
            new ShopProfile("Boutique U", null, null, null, null),
            TestContext.Current.CancellationToken)).ShouldBeTrue();
        var firstSeller = CreateUser("seller", Role.Seller);
        (await store.CreateUserAsync(
            firstSeller,
            owner.Id,
            TestContext.Current.CancellationToken)).ShouldBe(UserChangeOutcome.Succeeded);

        var duplicate = CreateUser(" SELLER ", Role.Seller);
        (await store.CreateUserAsync(
            duplicate,
            owner.Id,
            TestContext.Current.CancellationToken)).ShouldBe(UserChangeOutcome.UsernameAlreadyExists);

        (await context.Users.CountAsync(TestContext.Current.CancellationToken)).ShouldBe(2);
        (await context.AuditLogs.CountAsync(TestContext.Current.CancellationToken)).ShouldBe(2);
    }

    [Fact]
    public async Task DeactivateUserAsync_BR60_ProtectsLastActiveOwner()
    {
        await using var database = new SqliteTestDatabase();
        await database.InitializeAsync();
        await using var context = database.CreateContext();
        var store = new EfIdentityStore(context);
        var owner = CreateUser("owner", Role.Owner);
        (await store.CreateInitialOwnerAsync(
            owner,
            new ShopProfile("Boutique U", null, null, null, null),
            TestContext.Current.CancellationToken)).ShouldBeTrue();

        (await store.DeactivateUserAsync(
            owner.Id,
            owner.Id,
            owner.CreatedAtUtc,
            TestContext.Current.CancellationToken)).ShouldBe(UserChangeOutcome.LastActiveOwner);

        (await context.Users.SingleAsync(TestContext.Current.CancellationToken)).IsActive.ShouldBeTrue();
        (await context.AuditLogs.CountAsync(TestContext.Current.CancellationToken)).ShouldBe(1);
    }

    [Fact]
    public async Task ChangeUserRoleAsync_BR60_ProtectsLastActiveOwner()
    {
        await using var database = new SqliteTestDatabase();
        await database.InitializeAsync();
        await using var context = database.CreateContext();
        var store = new EfIdentityStore(context);
        var owner = CreateUser("owner", Role.Owner);
        (await store.CreateInitialOwnerAsync(
            owner,
            new ShopProfile("Boutique U", null, null, null, null),
            TestContext.Current.CancellationToken)).ShouldBeTrue();

        (await store.ChangeUserRoleAsync(
            owner.Id,
            Role.Seller,
            owner.Id,
            owner.CreatedAtUtc,
            TestContext.Current.CancellationToken)).ShouldBe(UserChangeOutcome.LastActiveOwner);

        (await context.Users.SingleAsync(TestContext.Current.CancellationToken)).Role.ShouldBe(Role.Owner);
        (await context.AuditLogs.CountAsync(TestContext.Current.CancellationToken)).ShouldBe(1);
    }

    [Fact]
    public async Task DeactivateUserAsync_BR60_AllowsDeactivationWhenAnotherOwnerRemains()
    {
        await using var database = new SqliteTestDatabase();
        await database.InitializeAsync();
        await using var context = database.CreateContext();
        var store = new EfIdentityStore(context);
        var firstOwner = CreateUser("owner", Role.Owner);
        (await store.CreateInitialOwnerAsync(
            firstOwner,
            new ShopProfile("Boutique U", null, null, null, null),
            TestContext.Current.CancellationToken)).ShouldBeTrue();
        var secondOwner = CreateUser("owner2", Role.Owner);
        (await store.CreateUserAsync(
            secondOwner,
            firstOwner.Id,
            TestContext.Current.CancellationToken)).ShouldBe(UserChangeOutcome.Succeeded);

        (await store.DeactivateUserAsync(
            firstOwner.Id,
            secondOwner.Id,
            firstOwner.CreatedAtUtc,
            TestContext.Current.CancellationToken)).ShouldBe(UserChangeOutcome.Succeeded);

        (await context.Users.CountAsync(
            user => user.Role == Role.Owner && user.IsActive,
            TestContext.Current.CancellationToken)).ShouldBe(1);
        (await context.AuditLogs.CountAsync(TestContext.Current.CancellationToken)).ShouldBe(3);
    }

    [Fact]
    public async Task ResetAndCompletePasswordChangeAsync_BR61_RequiresAndThenClearsPasswordChange()
    {
        await using var database = new SqliteTestDatabase();
        await database.InitializeAsync();
        await using var context = database.CreateContext();
        var store = new EfIdentityStore(context);
        var owner = CreateUser("owner", Role.Owner);
        (await store.CreateInitialOwnerAsync(
            owner,
            new ShopProfile("Boutique U", null, null, null, null),
            TestContext.Current.CancellationToken)).ShouldBeTrue();
        var seller = CreateUser("seller", Role.Seller);
        (await store.CreateUserAsync(seller, owner.Id, TestContext.Current.CancellationToken))
            .ShouldBe(UserChangeOutcome.Succeeded);

        var temporaryHash = new PasswordHash("temporary-hash", "temporary-salt", 600_000);
        (await store.ResetUserPasswordAsync(
            seller.Id,
            temporaryHash,
            owner.Id,
            owner.CreatedAtUtc,
            TestContext.Current.CancellationToken)).ShouldBe(UserChangeOutcome.Succeeded);
        var resetUser = await store.FindByUsernameAsync("seller", TestContext.Current.CancellationToken);
        resetUser!.MustChangePassword.ShouldBeTrue();
        resetUser.PasswordHash.ShouldBe(temporaryHash);

        var newHash = new PasswordHash("new-hash", "new-salt", 600_000);
        (await store.CompletePasswordChangeAsync(
            seller.Id,
            newHash,
            owner.CreatedAtUtc,
            TestContext.Current.CancellationToken)).ShouldBe(UserChangeOutcome.Succeeded);
        var changedUser = await store.FindByUsernameAsync("seller", TestContext.Current.CancellationToken);
        changedUser!.MustChangePassword.ShouldBeFalse();
        changedUser.PasswordHash.ShouldBe(newHash);

        var auditActions = await context.AuditLogs
            .OrderBy(log => log.Id)
            .Select(log => log.Action)
            .ToListAsync(TestContext.Current.CancellationToken);
        auditActions.ShouldContain("UserPasswordReset");
        auditActions.ShouldContain("UserPasswordChanged");
    }

    private static User CreateUser(string username, Role role) =>
        User.Create(
            username,
            username,
            role,
            new PasswordHash($"hash-{username}", $"salt-{username}", 600_000),
            new DateTime(2026, 11, 3, 8, 0, 0, DateTimeKind.Utc)).Value;
}
