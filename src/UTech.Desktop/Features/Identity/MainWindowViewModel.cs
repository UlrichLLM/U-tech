using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using UTech.Application.Abstractions;
using UTech.Application.Features.Identity;
using UTech.Desktop.Features.Catalog;
using UTech.Desktop.Features.Inventory;
using UTech.Desktop.Features.Invoices;
using UTech.Desktop.Features.Printing;
using UTech.Desktop.Features.ReferenceData;
using UTech.Desktop.Features.Reports;
using UTech.Desktop.Features.Sales;
using UTech.Desktop.Resources;
using UTech.Desktop.Shell;
using UTech.Domain.Identity;

namespace UTech.Desktop.Features.Identity;

public sealed partial class MainWindowViewModel(
    IIdentityStore identityStore,
    SetupOwnerHandler setupOwnerHandler,
    SignInHandler signInHandler,
    ListUsersHandler listUsersHandler,
    CreateUserHandler createUserHandler,
    DeactivateUserHandler deactivateUserHandler,
    ChangeUserRoleHandler changeUserRoleHandler,
    ResetUserPasswordHandler resetUserPasswordHandler,
    CompletePasswordChangeHandler completePasswordChangeHandler,
    UserSession userSession,
    ReferenceDataViewModel referenceData,
    CatalogProductViewModel catalogProduct,
    ProductListViewModel productList,
    InventoryViewModel inventory,
    PosCartViewModel posCart,
    SalesOperationsViewModel? salesOperations = null,
    CashSessionHistoryViewModel? cashSessionHistory = null,
    PrinterSettingsViewModel? printerSettings = null,
    ShopLogoViewModel? shopLogo = null,
    SalesReportViewModel? salesReport = null,
    ShellViewModel? shell = null) : ObservableObject
{
    public System.Collections.ObjectModel.ObservableCollection<UserSummary> Users { get; } = [];

    public ReferenceDataViewModel ReferenceData { get; } = referenceData;

    public CatalogProductViewModel CatalogProduct { get; } = catalogProduct;

    public ProductListViewModel ProductList { get; } = productList;

    public InventoryViewModel Inventory { get; } = inventory;

    public PosCartViewModel PosCart { get; } = posCart;

    public SalesOperationsViewModel? SalesOperations { get; } = salesOperations;

    public CashierViewModel? Cashier { get; } =
        salesOperations is not null && shell is not null
            ? new CashierViewModel(
                productList,
                posCart,
                salesOperations,
                shell,
                userSession,
                signInHandler)
            : null;

    public CashSessionHistoryViewModel? CashSessionHistory { get; } = cashSessionHistory;

    public PrinterSettingsViewModel? PrinterSettings { get; } = printerSettings;

    public ShopLogoViewModel? ShopLogo { get; } = shopLogo;

    public SalesReportViewModel? SalesReport { get; } = salesReport;

    public ShellViewModel? Shell { get; } = shell;

    [ObservableProperty]
    private bool _isSetupRequired;

    [ObservableProperty]
    private bool _isAuthenticated;

    [ObservableProperty]
    private bool _isBusy;

    [ObservableProperty]
    private string _shopName = string.Empty;

    [ObservableProperty]
    private string _address = string.Empty;

    [ObservableProperty]
    private string _phone = string.Empty;

    [ObservableProperty]
    private string _nif = string.Empty;

    [ObservableProperty]
    private string _stat = string.Empty;

    [ObservableProperty]
    private string _username = string.Empty;

    [ObservableProperty]
    private string _displayName = string.Empty;

    [ObservableProperty]
    private string _password = string.Empty;

    [ObservableProperty]
    private string _passwordConfirmation = string.Empty;

    [ObservableProperty]
    private string _errorMessage = string.Empty;

    [ObservableProperty]
    private string _newUsername = string.Empty;

    [ObservableProperty]
    private string _newDisplayName = string.Empty;

    [ObservableProperty]
    private string _newUserPassword = string.Empty;

    [ObservableProperty]
    private Role _newUserRole = Role.Seller;

    [ObservableProperty]
    private UserSummary? _selectedUser;

    [ObservableProperty]
    private Role _selectedUserRole = Role.Seller;

    [ObservableProperty]
    private bool _confirmDeactivation;

    [ObservableProperty]
    private string _temporaryPassword = string.Empty;

    [ObservableProperty]
    private string _newPassword = string.Empty;

    [ObservableProperty]
    private string _newPasswordConfirmation = string.Empty;

    public bool IsLoginRequired => !IsSetupRequired && !IsAuthenticated;

    public bool IsPasswordChangeRequired =>
        IsAuthenticated && userSession.User?.MustChangePassword == true;

    public bool CanManageUsers =>
        IsAuthenticated && !IsPasswordChangeRequired && userSession.Role == Role.Owner;

    public bool CanViewCashSessionHistory =>
        IsAuthenticated
        && !IsPasswordChangeRequired
        && Permissions.For(userSession.Role).Contains(Permission.ViewSalesHistory);

    public bool CanViewSalesReport => CanViewCashSessionHistory;

    public bool CanSell =>
        IsAuthenticated
        && !IsPasswordChangeRequired
        && Permissions.For(userSession.Role).Contains(Permission.Sell);

    public bool CanManageReferenceData => CanManageUsers;

    public bool CanManagePrinterSettings => CanManageUsers;

    public bool CanManageCatalog =>
        IsAuthenticated
        && !IsPasswordChangeRequired
        && Permissions.For(userSession.Role).Contains(Permission.ManageCatalog);

    public bool CanViewCatalog =>
        IsAuthenticated
        && !IsPasswordChangeRequired
        && Permissions.For(userSession.Role).Contains(Permission.ViewCatalog);

    public bool CanManageInventory =>
        IsAuthenticated
        && !IsPasswordChangeRequired
        && Permissions.For(userSession.Role).Contains(Permission.ManageInventory);

    public string SessionDisplayName => userSession.User?.DisplayName ?? string.Empty;

    public string SessionRole => userSession.Role == Role.Owner ? Strings.OwnerRole : Strings.SellerRole;

    public async Task InitializeAsync(CancellationToken cancellationToken)
    {
        IsSetupRequired = !await identityStore.HasUsersAsync(cancellationToken);
    }

    [RelayCommand]
    private async Task CreateOwnerAsync()
    {
        if (IsBusy)
        {
            return;
        }

        IsBusy = true;
        ErrorMessage = string.Empty;
        try
        {
            var result = await setupOwnerHandler.ExecuteAsync(
                new SetupOwnerCommand(
                    ShopName,
                    Username,
                    DisplayName,
                    Password,
                    PasswordConfirmation,
                    Address,
                    Phone,
                    Nif,
                    Stat),
                CancellationToken.None);
            if (!result.IsSuccess)
            {
                ErrorMessage = result.Error.Message;
                Password = string.Empty;
                PasswordConfirmation = string.Empty;
                return;
            }

            IsSetupRequired = false;
            Password = string.Empty;
            PasswordConfirmation = string.Empty;
            ErrorMessage = string.Empty;
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    private async Task SignInAsync()
    {
        if (IsBusy)
        {
            return;
        }

        IsBusy = true;
        ErrorMessage = string.Empty;
        try
        {
            var result = await signInHandler.ExecuteAsync(
                new SignInCommand(Username, Password),
                CancellationToken.None);
            Password = string.Empty;
            if (!result.IsSuccess)
            {
                ErrorMessage = result.Error.Message;
                return;
            }

            userSession.SignIn(result.Value);
            IsAuthenticated = true;
            Shell?.OnSignedIn();
            Cashier?.RefreshRole();
            OnPropertyChanged(nameof(SessionDisplayName));
            OnPropertyChanged(nameof(SessionRole));
            OnPropertyChanged(nameof(IsLoginRequired));
            OnPropertyChanged(nameof(IsPasswordChangeRequired));
            OnPropertyChanged(nameof(CanSell));
            OnPropertyChanged(nameof(CanManageUsers));
            OnPropertyChanged(nameof(CanManagePrinterSettings));
            OnPropertyChanged(nameof(CanViewCashSessionHistory));
            OnPropertyChanged(nameof(CanViewSalesReport));
            OnPropertyChanged(nameof(CanManageReferenceData));
            OnPropertyChanged(nameof(CanManageCatalog));
            OnPropertyChanged(nameof(CanViewCatalog));
            OnPropertyChanged(nameof(CanManageInventory));
            if (CanManageUsers)
            {
                await LoadUsersAsync(CancellationToken.None);
                await ReferenceData.InitializeAsync(CancellationToken.None);
                if (PrinterSettings is not null)
                {
                    await PrinterSettings.InitializeAsync(CancellationToken.None);
                }

                if (ShopLogo is not null)
                {
                    await ShopLogo.InitializeAsync(CancellationToken.None);
                }

                if (CashSessionHistory is not null)
                {
                    await CashSessionHistory.InitializeAsync(Users.ToArray(), CancellationToken.None);
                }

                if (SalesReport is not null)
                {
                    await SalesReport.LoadReportCommand.ExecuteAsync(null);
                }
            }

            if (CanManageCatalog)
            {
                await CatalogProduct.InitializeAsync(CancellationToken.None);
            }

            if (CanViewCatalog)
            {
                await ProductList.InitializeAsync(CancellationToken.None);
            }

            if (CanSell)
            {
                await PosCart.InitializeAsync(CancellationToken.None);
                if (SalesOperations is not null)
                {
                    await SalesOperations.InitializeAsync(CancellationToken.None);
                }
            }

            if (CanManageInventory)
            {
                await Inventory.InitializeAsync(CancellationToken.None);
            }
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    private async Task CreateUserAsync()
    {
        if (IsBusy)
        {
            return;
        }

        IsBusy = true;
        ErrorMessage = string.Empty;
        try
        {
            var result = await createUserHandler.ExecuteAsync(
                new CreateUserCommand(NewUsername, NewDisplayName, NewUserRole, NewUserPassword),
                CancellationToken.None);
            if (!result.IsSuccess)
            {
                ErrorMessage = result.Error.Message;
                NewUserPassword = string.Empty;
                return;
            }

            NewUsername = string.Empty;
            NewDisplayName = string.Empty;
            NewUserPassword = string.Empty;
            await LoadUsersAsync(CancellationToken.None);
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    private async Task DeactivateUserAsync()
    {
        if (IsBusy || SelectedUser is null || !ConfirmDeactivation)
        {
            return;
        }

        IsBusy = true;
        ErrorMessage = string.Empty;
        try
        {
            var userId = SelectedUser.Id;
            var result = await deactivateUserHandler.ExecuteAsync(
                new DeactivateUserCommand(userId),
                CancellationToken.None);
            if (!result.IsSuccess)
            {
                ErrorMessage = result.Error.Message;
                return;
            }

            if (userId == userSession.Id)
            {
                LockScreen();
                return;
            }

            ConfirmDeactivation = false;
            await LoadUsersAsync(CancellationToken.None);
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    private async Task ChangeSelectedUserRoleAsync()
    {
        if (IsBusy || SelectedUser is null)
        {
            return;
        }

        IsBusy = true;
        ErrorMessage = string.Empty;
        try
        {
            var userId = SelectedUser.Id;
            var result = await changeUserRoleHandler.ExecuteAsync(
                new ChangeUserRoleCommand(userId, SelectedUserRole),
                CancellationToken.None);
            if (!result.IsSuccess)
            {
                ErrorMessage = result.Error.Message;
                return;
            }

            if (userId == userSession.Id && SelectedUserRole != Role.Owner)
            {
                LockScreen();
                return;
            }

            await LoadUsersAsync(CancellationToken.None);
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    private async Task ResetUserPasswordAsync()
    {
        if (IsBusy || SelectedUser is null)
        {
            return;
        }

        IsBusy = true;
        ErrorMessage = string.Empty;
        try
        {
            var result = await resetUserPasswordHandler.ExecuteAsync(
                new ResetUserPasswordCommand(SelectedUser.Id, TemporaryPassword),
                CancellationToken.None);
            TemporaryPassword = string.Empty;
            if (!result.IsSuccess)
            {
                ErrorMessage = result.Error.Message;
                return;
            }

            await LoadUsersAsync(CancellationToken.None);
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    private async Task CompletePasswordChangeAsync()
    {
        if (IsBusy)
        {
            return;
        }

        if (!string.Equals(NewPassword, NewPasswordConfirmation, StringComparison.Ordinal))
        {
            ErrorMessage = Strings.PasswordMismatch;
            NewPassword = string.Empty;
            NewPasswordConfirmation = string.Empty;
            return;
        }

        IsBusy = true;
        ErrorMessage = string.Empty;
        try
        {
            var result = await completePasswordChangeHandler.ExecuteAsync(
                new CompletePasswordChangeCommand(NewPassword),
                CancellationToken.None);
            NewPassword = string.Empty;
            NewPasswordConfirmation = string.Empty;
            if (!result.IsSuccess)
            {
                ErrorMessage = result.Error.Message;
                return;
            }

            if (userSession.User is { } user)
            {
                userSession.SignIn(user with { MustChangePassword = false });
            }

            OnPropertyChanged(nameof(IsPasswordChangeRequired));
            OnPropertyChanged(nameof(CanSell));
            OnPropertyChanged(nameof(CanManageUsers));
            OnPropertyChanged(nameof(CanManagePrinterSettings));
            OnPropertyChanged(nameof(CanViewCashSessionHistory));
            OnPropertyChanged(nameof(CanViewSalesReport));
            OnPropertyChanged(nameof(CanManageReferenceData));
            OnPropertyChanged(nameof(CanManageCatalog));
            OnPropertyChanged(nameof(CanViewCatalog));
            OnPropertyChanged(nameof(CanManageInventory));
            if (CanManageUsers)
            {
                await LoadUsersAsync(CancellationToken.None);
                await ReferenceData.InitializeAsync(CancellationToken.None);
                if (PrinterSettings is not null)
                {
                    await PrinterSettings.InitializeAsync(CancellationToken.None);
                }

                if (ShopLogo is not null)
                {
                    await ShopLogo.InitializeAsync(CancellationToken.None);
                }

                if (CashSessionHistory is not null)
                {
                    await CashSessionHistory.InitializeAsync(Users.ToArray(), CancellationToken.None);
                }

                if (SalesReport is not null)
                {
                    await SalesReport.LoadReportCommand.ExecuteAsync(null);
                }
            }

            if (CanManageCatalog)
            {
                await CatalogProduct.InitializeAsync(CancellationToken.None);
            }

            if (CanViewCatalog)
            {
                await ProductList.InitializeAsync(CancellationToken.None);
            }

            if (CanSell)
            {
                await PosCart.InitializeAsync(CancellationToken.None);
                if (SalesOperations is not null)
                {
                    await SalesOperations.InitializeAsync(CancellationToken.None);
                }
            }

            if (CanManageInventory)
            {
                await Inventory.InitializeAsync(CancellationToken.None);
            }
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    private void LockScreen()
    {
        userSession.SignOut();
        IsAuthenticated = false;
        Shell?.Clear();
        Password = string.Empty;
        ErrorMessage = string.Empty;
        Users.Clear();
        OnPropertyChanged(nameof(SessionDisplayName));
        OnPropertyChanged(nameof(SessionRole));
        OnPropertyChanged(nameof(IsLoginRequired));
        OnPropertyChanged(nameof(IsPasswordChangeRequired));
        OnPropertyChanged(nameof(CanSell));
        OnPropertyChanged(nameof(CanManageUsers));
        OnPropertyChanged(nameof(CanManagePrinterSettings));
        OnPropertyChanged(nameof(CanViewCashSessionHistory));
        OnPropertyChanged(nameof(CanViewSalesReport));
        OnPropertyChanged(nameof(CanManageReferenceData));
        OnPropertyChanged(nameof(CanManageCatalog));
        OnPropertyChanged(nameof(CanViewCatalog));
        OnPropertyChanged(nameof(CanManageInventory));
        ReferenceData.Clear();
        PrinterSettings?.Clear();
        ShopLogo?.Clear();
        CatalogProduct.Clear();
        ProductList.Clear();
        Inventory.Clear();
        PosCart.Clear();
        SalesOperations?.ClearSessionData();
        CashSessionHistory?.Clear();
        SalesReport?.Clear();
    }

    private async Task LoadUsersAsync(CancellationToken cancellationToken)
    {
        var result = await listUsersHandler.ExecuteAsync(cancellationToken);
        if (!result.IsSuccess)
        {
            ErrorMessage = result.Error.Message;
            return;
        }

        Users.Clear();
        foreach (var user in result.Value)
        {
            Users.Add(user);
        }

        SelectedUser = Users.FirstOrDefault();
    }

    partial void OnSelectedUserChanged(UserSummary? value)
    {
        SelectedUserRole = value?.Role ?? Role.Seller;
        ConfirmDeactivation = false;
        TemporaryPassword = string.Empty;
    }

    partial void OnIsSetupRequiredChanged(bool value) =>
        OnPropertyChanged(nameof(IsLoginRequired));
}
