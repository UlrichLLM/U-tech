using System.IO;
using UTech.Application.Abstractions;
using UTech.Application.Features.Catalog;
using UTech.Application.Features.Identity;
using UTech.Application.Features.Inventory;
using UTech.Application.Features.ReferenceData;
using UTech.Application.Security;
using UTech.Desktop.Features.Catalog;
using UTech.Desktop.Features.Identity;
using UTech.Desktop.Features.Inventory;
using UTech.Desktop.Features.ReferenceData;
using UTech.Desktop.Features.Sales;
using UTech.Domain.Identity;
using UTech.Infrastructure.Images;

namespace UTech.Desktop.Tests.Identity;

public sealed class MainWindowViewModelTests
{
    private static readonly DateTime NowUtc = new(2026, 11, 3, 8, 0, 0, DateTimeKind.Utc);

    [Fact]
    public async Task InitializeAndSetupOwner_RequiresSetupThenShowsLogin()
    {
        var store = new MemoryIdentityStore();
        var viewModel = CreateViewModel(store);

        await viewModel.InitializeAsync(TestContext.Current.CancellationToken);

        Assert.True(viewModel.IsSetupRequired);
        Assert.False(viewModel.IsLoginRequired);
        Assert.Empty(viewModel.AuthenticationShopName);

        viewModel.ShopName = "Boutique U";
        viewModel.ContinueSetupCommand.Execute(null);
        viewModel.Username = "owner";
        viewModel.DisplayName = "Propriétaire";
        viewModel.Password = "motdepasse";
        viewModel.PasswordConfirmation = "motdepasse";
        await viewModel.CreateOwnerCommand.ExecuteAsync(null);

        Assert.False(viewModel.IsSetupRequired);
        Assert.True(viewModel.IsLoginRequired);
        Assert.Equal("Boutique U", viewModel.AuthenticationShopName);
        Assert.Empty(viewModel.Password);
        Assert.Empty(viewModel.PasswordConfirmation);
        Assert.Single(store.Users);
    }

    [Fact]
    public async Task SetupWizard_NavigatesAndPreservesShopValues()
    {
        var viewModel = CreateViewModel(new MemoryIdentityStore());
        await viewModel.InitializeAsync(TestContext.Current.CancellationToken);

        viewModel.ContinueSetupCommand.Execute(null);
        Assert.Equal(1, viewModel.SetupStep);
        Assert.NotEmpty(viewModel.ShopNameError);

        viewModel.ShopName = "Boutique U";
        viewModel.Address = "Antananarivo";
        viewModel.ContinueSetupCommand.Execute(null);

        Assert.Equal(2, viewModel.SetupStep);
        Assert.Equal("Boutique U", viewModel.ShopName);
        Assert.Equal("Antananarivo", viewModel.Address);
        viewModel.Username = "owner";
        viewModel.Password = "motdepasse";
        viewModel.PasswordConfirmation = "motdepasse";

        viewModel.PreviousSetupStepCommand.Execute(null);

        Assert.Equal(1, viewModel.SetupStep);
        Assert.Equal("Boutique U", viewModel.ShopName);
        Assert.Equal("Antananarivo", viewModel.Address);
        Assert.Equal("owner", viewModel.Username);
        Assert.Equal("motdepasse", viewModel.Password);
        Assert.Equal("motdepasse", viewModel.PasswordConfirmation);
    }

    [Fact]
    public async Task CreateOwnerCommand_RequiresValidRequiredFieldsAndMatchingPassword()
    {
        var viewModel = CreateViewModel(new MemoryIdentityStore());
        await viewModel.InitializeAsync(TestContext.Current.CancellationToken);
        viewModel.ShopName = "Boutique U";
        viewModel.ContinueSetupCommand.Execute(null);

        Assert.False(viewModel.CreateOwnerCommand.CanExecute(null));
        viewModel.Username = "owner";
        viewModel.DisplayName = "Propriétaire";
        viewModel.Password = "1234567";
        viewModel.PasswordConfirmation = "1234567";
        Assert.False(viewModel.CreateOwnerCommand.CanExecute(null));

        viewModel.Username = "owner with spaces";
        viewModel.Password = "12345678";
        viewModel.PasswordConfirmation = "12345678";
        Assert.False(viewModel.CreateOwnerCommand.CanExecute(null));

        viewModel.Username = "owner";
        viewModel.Password = "12345678";
        viewModel.PasswordConfirmation = "different";
        Assert.False(viewModel.CreateOwnerCommand.CanExecute(null));
        viewModel.PasswordConfirmation = "12345678";
        Assert.True(viewModel.CreateOwnerCommand.CanExecute(null));
        Assert.True(viewModel.PasswordHasMinimumLength);
        Assert.True(viewModel.PasswordsMatch);
    }

    [Fact]
    public async Task SignInAndLockScreen_StoresThenClearsCurrentUser()
    {
        var store = new MemoryIdentityStore();
        store.AddOwner("owner", "motdepasse");
        var session = new UserSession();
        var viewModel = CreateViewModel(store, session);

        await viewModel.InitializeAsync(TestContext.Current.CancellationToken);
        viewModel.Username = "owner";
        viewModel.Password = "motdepasse";
        await viewModel.SignInCommand.ExecuteAsync(null);

        Assert.True(viewModel.IsAuthenticated);
        Assert.Equal("Propriétaire", viewModel.SessionDisplayName);
        Assert.Equal("Propriétaire", viewModel.SessionRole);
        Assert.Equal(Role.Owner, session.Role);
        Assert.True(viewModel.CanManagePrinterSettings);
        Assert.True(viewModel.CanManageBackups);
        Assert.True(viewModel.CanSell);
        Assert.True(viewModel.CanViewCashSessionHistory);
        Assert.Equal(10_000, viewModel.PosCart.MaximumDiscountBasisPoints);
        Assert.True(viewModel.CanManageReferenceData);
        Assert.Single(viewModel.ReferenceData.SizeScales);
        Assert.True(viewModel.CanManageCatalog);
        Assert.Single(viewModel.CatalogProduct.Categories);
        Assert.True(viewModel.CanViewCatalog);
        Assert.Empty(viewModel.ProductList.Products);
        Assert.True(viewModel.CanManageInventory);

        viewModel.LockScreenCommand.Execute(null);

        Assert.False(viewModel.IsAuthenticated);
        Assert.True(viewModel.IsLoginRequired);
        Assert.Equal(0, session.Id);
        Assert.Equal("owner", viewModel.Username);
        Assert.Empty(viewModel.ErrorMessage);
        Assert.Empty(viewModel.ReferenceData.SizeScales);
        Assert.Empty(viewModel.CatalogProduct.Categories);
        Assert.Empty(viewModel.ProductList.Products);
        Assert.False(viewModel.CanManageInventory);
        Assert.False(viewModel.CanSell);
        Assert.False(viewModel.CanViewCashSessionHistory);
        Assert.Equal(0, viewModel.PosCart.MaximumDiscountBasisPoints);

        viewModel.SignOutCommand.Execute(null);

        Assert.Empty(viewModel.Username);
    }

    [Fact]
    public async Task SignInAsSeller_LoadsReadOnlyCatalogAndLockScreenClearsIt()
    {
        var store = new MemoryIdentityStore();
        store.AddOwner("seller", "motdepasse", Role.Seller);
        var viewModel = CreateViewModel(store, currentRole: Role.Seller);

        await viewModel.InitializeAsync(TestContext.Current.CancellationToken);
        viewModel.Username = "seller";
        viewModel.Password = "motdepasse";
        await viewModel.SignInCommand.ExecuteAsync(null);

        Assert.True(viewModel.CanSell);
        Assert.Equal(500, viewModel.PosCart.MaximumDiscountBasisPoints);
        Assert.True(viewModel.CanViewCatalog);
        Assert.False(viewModel.CanManageCatalog);
        Assert.False(viewModel.CanManagePrinterSettings);
        Assert.False(viewModel.CanManageBackups);
        Assert.False(viewModel.CanManageInventory);
        Assert.False(viewModel.CanViewCashSessionHistory);
        Assert.Empty(viewModel.ProductList.Products);

        viewModel.LockScreenCommand.Execute(null);

        Assert.False(viewModel.CanSell);
        Assert.Equal(0, viewModel.PosCart.MaximumDiscountBasisPoints);
        Assert.False(viewModel.CanViewCatalog);
        Assert.Empty(viewModel.ProductList.Products);
    }

    [Fact]
    public async Task SignIn_WithInvalidCredentials_ShowsErrorAndClearsPassword()
    {
        var store = new MemoryIdentityStore();
        store.AddOwner("owner", "motdepasse");
        var viewModel = CreateViewModel(store);

        await viewModel.InitializeAsync(TestContext.Current.CancellationToken);
        viewModel.Username = "owner";
        viewModel.Password = "incorrect";
        await viewModel.SignInCommand.ExecuteAsync(null);

        Assert.False(viewModel.IsAuthenticated);
        Assert.Equal("Identifiant ou mot de passe incorrect.", viewModel.ErrorMessage);
        Assert.Empty(viewModel.Password);
    }

    [Fact]
    public async Task SignIn_WithUnknownUsername_ShowsSameGenericCredentialMessage()
    {
        var viewModel = CreateViewModel(new MemoryIdentityStore());
        await viewModel.InitializeAsync(TestContext.Current.CancellationToken);
        viewModel.Username = "absent";
        viewModel.Password = "motdepasse";

        await viewModel.SignInCommand.ExecuteAsync(null);

        Assert.False(viewModel.IsAuthenticated);
        Assert.Equal("Identifiant ou mot de passe incorrect.", viewModel.ErrorMessage);
        Assert.DoesNotContain("motdepasse", viewModel.ErrorMessage, StringComparison.Ordinal);
    }

    [Fact]
    public async Task SignIn_AfterFifthInvalidAttempt_ShowsLockoutDurationAndNeverPassword()
    {
        var store = new MemoryIdentityStore();
        store.AddOwner("owner", "motdepasse");
        var viewModel = CreateViewModel(store);
        await viewModel.InitializeAsync(TestContext.Current.CancellationToken);

        for (var attempt = 0; attempt < 5; attempt++)
        {
            viewModel.Username = "owner";
            viewModel.Password = "incorrect";
            await viewModel.SignInCommand.ExecuteAsync(null);
        }

        Assert.Equal("Compte verrouillé. Réessayez dans 1 min.", viewModel.ErrorMessage);
        Assert.DoesNotContain("incorrect", viewModel.ErrorMessage, StringComparison.Ordinal);
        Assert.Empty(viewModel.Password);
    }

    [Fact]
    public async Task SignIn_WithDeactivatedAccount_ShowsNeutralMessage()
    {
        var store = new MemoryIdentityStore();
        store.AddOwner("owner", "motdepasse");
        store.Users.Single().Deactivate();
        var viewModel = CreateViewModel(store);
        await viewModel.InitializeAsync(TestContext.Current.CancellationToken);
        viewModel.Username = "owner";
        viewModel.Password = "motdepasse";

        await viewModel.SignInCommand.ExecuteAsync(null);

        Assert.Equal("Connexion impossible. Contactez le Propriétaire.", viewModel.ErrorMessage);
        Assert.DoesNotContain("motdepasse", viewModel.ErrorMessage, StringComparison.Ordinal);
    }

    [Fact]
    public async Task CreateOwner_WhenServerRejectsSetup_KeepsNonSecretValuesAndClearsPasswords()
    {
        var store = new MemoryIdentityStore();
        var viewModel = CreateViewModel(store);
        await viewModel.InitializeAsync(TestContext.Current.CancellationToken);
        store.AddOwner("existing", "motdepasse");

        viewModel.ShopName = "Boutique U";
        viewModel.ContinueSetupCommand.Execute(null);
        viewModel.Username = "owner";
        viewModel.DisplayName = "Propriétaire";
        viewModel.Password = "motdepasse";
        viewModel.PasswordConfirmation = "motdepasse";

        await viewModel.CreateOwnerCommand.ExecuteAsync(null);

        Assert.Equal("Boutique U", viewModel.ShopName);
        Assert.Equal("owner", viewModel.Username);
        Assert.Equal("Propriétaire", viewModel.DisplayName);
        Assert.Empty(viewModel.Password);
        Assert.Empty(viewModel.PasswordConfirmation);
        Assert.DoesNotContain("motdepasse", viewModel.ErrorMessage, StringComparison.Ordinal);
    }

    [Fact]
    public async Task SignIn_AfterPasswordReset_RequiresChangeBeforeAccountAccess()
    {
        var store = new MemoryIdentityStore();
        store.AddOwner("seller", "temporaire", Role.Seller, mustChangePassword: true);
        var session = new UserSession();
        var viewModel = CreateViewModel(store, session, Role.Seller);
        await viewModel.InitializeAsync(TestContext.Current.CancellationToken);
        viewModel.Username = "seller";
        viewModel.Password = "temporaire";

        await viewModel.SignInCommand.ExecuteAsync(null);

        Assert.True(viewModel.IsAuthenticated);
        Assert.True(viewModel.IsPasswordChangeRequired);
        Assert.False(viewModel.CanSell);
        Assert.False(viewModel.CanManageUsers);

        viewModel.NewPassword = "nouveaumdp";
        viewModel.NewPasswordConfirmation = "nouveaumdp";
        await viewModel.CompletePasswordChangeCommand.ExecuteAsync(null);

        Assert.False(viewModel.IsPasswordChangeRequired);
        Assert.True(viewModel.CanSell);
        Assert.False(session.User!.MustChangePassword);
        Assert.Empty(viewModel.NewPassword);
        Assert.Equal("nouveaumdp", store.Users.Single().PasswordHash.Hash);
    }

    private static MainWindowViewModel CreateViewModel(
        MemoryIdentityStore store,
        UserSession? session = null,
        Role currentRole = Role.Owner)
    {
        var clock = new TestClock(NowUtc);
        var hasher = new TestPasswordHasher();
        var currentUser = new TestCurrentUser(42, currentRole);
        var authorization = new UTech.Application.Authorization.AuthorizationService(currentUser);
        var catalogStore = new MemoryCatalogStore();
        var imageStorage = new ProductImageStorage(Path.GetTempPath());
        var inventory = new InventoryViewModel(new InventoryHandler(
            new MemoryInventoryStore(),
            authorization,
            currentUser,
            clock));
        var referenceData = new ReferenceDataViewModel(new ReferenceDataHandler(
            new MemoryReferenceDataStore(),
            authorization,
            currentUser,
            clock));
        var catalogProduct = new CatalogProductViewModel(new CreateProductHandler(
            catalogStore,
            authorization,
            currentUser,
            imageStorage,
            clock));
        var productList = new ProductListViewModel(
            new ListProductsHandler(catalogStore, authorization),
            new ProductLifecycleHandler(catalogStore, authorization, currentUser, clock),
            imageStorage);
        var discountPolicyHandler = new UTech.Application.Features.Sales.GetCartDiscountPolicyHandler(
            new MemoryCartDiscountPolicyStore(),
            authorization,
            currentUser);
        var posCart = new PosCartViewModel(productList, discountPolicyHandler);
        return new MainWindowViewModel(
            store,
            new SetupOwnerHandler(store, hasher, clock),
            new SignInHandler(store, hasher, clock),
            new ListUsersHandler(store, authorization),
            new CreateUserHandler(store, hasher, authorization, currentUser, clock),
            new DeactivateUserHandler(store, authorization, currentUser, clock),
            new ChangeUserRoleHandler(store, authorization, currentUser, clock),
            new ResetUserPasswordHandler(store, hasher, authorization, currentUser, clock),
            new CompletePasswordChangeHandler(store, hasher, authorization, currentUser, clock),
            session ?? new UserSession(),
            referenceData,
            catalogProduct,
            productList,
            inventory,
            posCart);
    }

    private sealed class MemoryInventoryStore : IInventoryStore
    {
        public Task<PagedInventory> GetInventoryAsync(
            InventoryQuery query,
            CancellationToken cancellationToken) =>
            Task.FromResult(new PagedInventory([], 0, query.PageIndex, query.PageSize));

        public Task<StockValuation> GetValuationAsync(CancellationToken cancellationToken) =>
            Task.FromResult(new StockValuation(0, 0, 0, 0));

        public Task<PagedStockMovements> GetMovementHistoryAsync(
            StockMovementQuery query,
            CancellationToken cancellationToken) =>
            Task.FromResult(new PagedStockMovements([], 0, query.PageIndex, query.PageSize));

        public Task<StockMovementSaveOutcome> RecordMovementAsync(
            RecordStockMovementCommand command,
            long actorUserId,
            DateTime createdAtUtc,
            DateOnly businessDate,
            CancellationToken cancellationToken) =>
            Task.FromResult(StockMovementSaveOutcome.Succeeded);
    }

    private sealed class MemoryCartDiscountPolicyStore : ICartDiscountPolicyStore
    {
        public Task<int> GetMaximumSellerDiscountBasisPointsAsync(CancellationToken cancellationToken) =>
            Task.FromResult(500);
    }

    private sealed class MemoryReferenceDataStore : IReferenceDataStore
    {
        public Task<ReferenceDataSnapshot> ListAsync(CancellationToken cancellationToken) =>
            Task.FromResult(new ReferenceDataSnapshot(
                [new SizeScaleReference(1, "LETTERS", "Tailles alphabétiques")],
                [],
                [],
                [],
                []));

        public Task<ReferenceDataSaveOutcome> SaveCategoryAsync(
            CategoryReference category,
            long actorUserId,
            DateTime atUtc,
            CancellationToken cancellationToken) =>
            Task.FromResult(ReferenceDataSaveOutcome.Succeeded);

        public Task<ReferenceDataSaveOutcome> SaveSizeAsync(
            SizeReference size,
            long actorUserId,
            DateTime atUtc,
            CancellationToken cancellationToken) =>
            Task.FromResult(ReferenceDataSaveOutcome.Succeeded);

        public Task<ReferenceDataSaveOutcome> SaveColorAsync(
            ColorReference color,
            long actorUserId,
            DateTime atUtc,
            CancellationToken cancellationToken) =>
            Task.FromResult(ReferenceDataSaveOutcome.Succeeded);

        public Task<ReferenceDataSaveOutcome> SavePaymentMethodAsync(
            PaymentMethodReference paymentMethod,
            long actorUserId,
            DateTime atUtc,
            CancellationToken cancellationToken) =>
            Task.FromResult(ReferenceDataSaveOutcome.Succeeded);
    }

    private sealed class MemoryCatalogStore : ICatalogStore, IProductLifecycleStore
    {
        public Task<CatalogOptions> GetOptionsAsync(CancellationToken cancellationToken) =>
            Task.FromResult(new CatalogOptions(
                [new CatalogCategoryOption(1, "TSH", "T-shirts", 1)],
                [new CatalogColorOption(1, "NOI", "Noir")],
                [new CatalogSizeOption(1, 1, "S", "S", 0)]));

        public Task<CatalogCreationResult> CreateProductAsync(
            CreateProductCommand command,
            long actorUserId,
            DateTime createdAtUtc,
            CancellationToken cancellationToken) =>
            Task.FromResult(new CatalogCreationResult(
                CatalogSaveOutcome.Succeeded,
                new CreatedProductSummary(1, "TSH-0001", command.Name, [])));

        public Task<PagedCatalogProducts> GetProductsAsync(
            ProductListQuery query,
            CancellationToken cancellationToken) =>
            Task.FromResult(new PagedCatalogProducts([], 0, query.PageIndex, query.PageSize));

        public Task<IReadOnlyList<CatalogVariantItem>> GetVariantsAsync(
            long productId,
            CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<CatalogVariantItem>>([]);

        public Task<CatalogLifecycleOutcome> DeactivateProductAsync(
            long productId,
            long actorUserId,
            DateTime atUtc,
            CancellationToken cancellationToken) =>
            Task.FromResult(CatalogLifecycleOutcome.Succeeded);

        public Task<CatalogLifecycleOutcome> DeactivateVariantAsync(
            long variantId,
            long actorUserId,
            DateTime atUtc,
            CancellationToken cancellationToken) =>
            Task.FromResult(CatalogLifecycleOutcome.Succeeded);
    }

    private sealed class MemoryIdentityStore : IIdentityStore
    {
        private readonly List<User> _users = [];

        public List<User> Users => _users;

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
            CancellationToken cancellationToken) => Task.CompletedTask;

        public Task<IReadOnlyList<UserSummary>> ListUsersAsync(CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<UserSummary>>(_users
                .Select(user => new UserSummary(
                    user.Id,
                    user.Username,
                    user.DisplayName,
                    user.Role,
                    user.IsActive,
                    user.MustChangePassword))
                .ToArray());

        public Task<UserChangeOutcome> CreateUserAsync(
            User user,
            long actorUserId,
            CancellationToken cancellationToken)
        {
            _users.Add(user);
            return Task.FromResult(UserChangeOutcome.Succeeded);
        }

        public Task<UserChangeOutcome> DeactivateUserAsync(
            long userId,
            long actorUserId,
            DateTime atUtc,
            CancellationToken cancellationToken)
        {
            var user = _users.SingleOrDefault(candidate => candidate.Id == userId);
            if (user is null)
            {
                return Task.FromResult(UserChangeOutcome.NotFound);
            }

            user.Deactivate();
            return Task.FromResult(UserChangeOutcome.Succeeded);
        }

        public Task<UserChangeOutcome> ChangeUserRoleAsync(
            long userId,
            Role role,
            long actorUserId,
            DateTime atUtc,
            CancellationToken cancellationToken)
        {
            var user = _users.SingleOrDefault(candidate => candidate.Id == userId);
            if (user is null)
            {
                return Task.FromResult(UserChangeOutcome.NotFound);
            }

            user.ChangeRole(role);
            return Task.FromResult(UserChangeOutcome.Succeeded);
        }

        public Task<UserChangeOutcome> ResetUserPasswordAsync(
            long userId,
            PasswordHash passwordHash,
            long actorUserId,
            DateTime atUtc,
            CancellationToken cancellationToken)
        {
            var user = _users.SingleOrDefault(candidate => candidate.Id == userId);
            if (user is null)
            {
                return Task.FromResult(UserChangeOutcome.NotFound);
            }

            user.ResetPassword(passwordHash);
            return Task.FromResult(UserChangeOutcome.Succeeded);
        }

        public Task<UserChangeOutcome> CompletePasswordChangeAsync(
            long userId,
            PasswordHash passwordHash,
            DateTime atUtc,
            CancellationToken cancellationToken)
        {
            var user = _users.FirstOrDefault();
            if (user is null)
            {
                return Task.FromResult(UserChangeOutcome.NotFound);
            }

            user.CompletePasswordChange(passwordHash);
            return Task.FromResult(UserChangeOutcome.Succeeded);
        }

        public void AddOwner(
            string username,
            string password,
            Role role = Role.Owner,
            bool mustChangePassword = false)
        {
            var user = User.Create(
                username,
                "Propriétaire",
                role,
                new TestPasswordHasher().Hash(password),
                NowUtc).Value;
            if (mustChangePassword)
            {
                user.ResetPassword(new TestPasswordHasher().Hash(password));
            }

            _users.Add(user);
        }
    }

    private sealed class TestCurrentUser(long id, Role role) : ICurrentUser
    {
        public long Id { get; } = id;

        public Role Role { get; } = role;

        public bool MustChangePassword => true;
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
