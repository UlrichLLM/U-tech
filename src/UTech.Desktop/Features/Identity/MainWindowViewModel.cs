using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using UTech.Application.Abstractions;
using UTech.Application.Features.Identity;
using UTech.Desktop.Features.Audit;
using UTech.Desktop.Features.Backup;
using UTech.Desktop.Features.Catalog;
using UTech.Desktop.Features.Inventory;
using UTech.Desktop.Features.Invoices;
using UTech.Desktop.Features.Printing;
using UTech.Desktop.Features.ReferenceData;
using UTech.Desktop.Features.Reports;
using UTech.Desktop.Features.Sales;
using UTech.Desktop.Features.Settings;
using UTech.Desktop.Resources;
using UTech.Desktop.Shell;
using UTech.Domain.Common;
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
    ShopProfileViewModel? shopProfile = null,
    ShopLogoViewModel? shopLogo = null,
    SalesReportViewModel? salesReport = null,
    ShellViewModel? shell = null,
    ReportsViewModel? reports = null,
    BackupViewModel? backup = null,
    AuditViewModel? audit = null,
    ResetApplicationHandler? resetApplicationHandler = null) : ObservableObject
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

    public ShopProfileViewModel? ShopProfile { get; } = shopProfile;

    public ShopLogoViewModel? ShopLogo { get; } = shopLogo;

    public SalesReportViewModel? SalesReport { get; } = salesReport;

    public ReportsViewModel? Reports { get; } = reports;

    public BackupViewModel? Backup { get; } = backup;

    public AuditViewModel? Audit { get; } = audit;

    public ShellViewModel? Shell { get; } = shell;

    public Task<Result<ApplicationResetInfo>> ResetApplicationAsync(
        string password,
        CancellationToken cancellationToken) =>
        resetApplicationHandler is null
            ? Task.FromResult(Result<ApplicationResetInfo>.Failure(new Error(
                "Reset.Unavailable",
                "La réinitialisation de l'application n'est pas disponible.")))
            : resetApplicationHandler.ExecuteAsync(
                new ResetApplicationCommand(password),
                cancellationToken);

    [ObservableProperty]
    private bool _isSetupRequired;

    [ObservableProperty]
    private bool _isAuthenticated;

    [ObservableProperty]
    private bool _isBusy;

    [ObservableProperty]
    private string _shopName = string.Empty;

    [ObservableProperty]
    private int _setupStep = 1;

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
    private string _authenticationShopName = string.Empty;

    [ObservableProperty]
    private string _setupCompleteMessage = string.Empty;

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

    public bool CanSell =>
        IsAuthenticated
        && !IsPasswordChangeRequired
        && Permissions.For(userSession.Role).Contains(Permission.Sell);

    public bool CanManageReferenceData => CanManageUsers;

    public bool CanManagePrinterSettings => CanManageUsers;

    public bool CanManageBackups => CanManagePrinterSettings;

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

    public bool PasswordHasMinimumLength => Password.Length >= 8;

    public bool PasswordsMatch =>
        PasswordConfirmation.Length > 0
        && string.Equals(Password, PasswordConfirmation, StringComparison.Ordinal);

    public string ShopNameError =>
        string.IsNullOrWhiteSpace(ShopName) || ShopName.Trim().Length > 120
            ? Strings.SetupShopNameError
            : string.Empty;

    public string UsernameError =>
        !IsValidSetupUsername(Username)
            ? Strings.SetupUsernameError
            : string.Empty;

    public string DisplayNameError =>
        string.IsNullOrWhiteSpace(DisplayName) || DisplayName.Trim().Length > 80
            ? Strings.SetupDisplayNameError
            : string.Empty;

    public string PasswordError =>
        !PasswordHasMinimumLength
            ? Strings.SetupPasswordError
            : string.Empty;

    public string PasswordConfirmationError =>
        !PasswordsMatch
            ? Strings.SetupPasswordConfirmationError
            : string.Empty;

    public string SetupActionReason =>
        SetupStep == 1
            ? ShopNameError
            : ShopNameError.Length > 0
                ? ShopNameError
                : UsernameError.Length > 0
                    ? UsernameError
                    : DisplayNameError.Length > 0
                        ? DisplayNameError
                        : PasswordError.Length > 0
                            ? PasswordError
                            : PasswordConfirmationError.Length > 0
                                ? PasswordConfirmationError
                                : IsOwnerFormValid
                                    ? string.Empty
                                    : Strings.SetupValidationSummary;

    public async Task InitializeAsync(CancellationToken cancellationToken)
    {
        IsSetupRequired = !await identityStore.HasUsersAsync(cancellationToken);
        AuthenticationShopName = IsSetupRequired
            ? string.Empty
            : await identityStore.GetShopNameAsync(cancellationToken) ?? string.Empty;
    }

    [RelayCommand(CanExecute = nameof(CanCreateOwner))]
    private async Task CreateOwnerAsync()
    {
        if (IsBusy || !IsOwnerFormValid)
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
            AuthenticationShopName = ShopName.Trim();
            SetupCompleteMessage = Strings.AuthenticationSetupSuccess;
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
    private void ContinueSetup()
    {
        if (string.IsNullOrWhiteSpace(ShopName) || ShopName.Trim().Length > 120)
        {
            return;
        }

        SetupStep = 2;
        ErrorMessage = string.Empty;
    }

    [RelayCommand]
    private void PreviousSetupStep()
    {
        SetupStep = 1;
        ErrorMessage = string.Empty;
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
                ErrorMessage = AuthenticationErrorMessageFormatter.Format(result.Error);
                return;
            }

            SetupCompleteMessage = string.Empty;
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
            OnPropertyChanged(nameof(CanManageBackups));
            OnPropertyChanged(nameof(CanViewCashSessionHistory));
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

                if (ShopProfile is not null)
                {
                    await ShopProfile.InitializeAsync(CancellationToken.None);
                }

                if (ShopLogo is not null)
                {
                    await ShopLogo.InitializeAsync(CancellationToken.None);
                }

                if (CashSessionHistory is not null)
                {
                    await CashSessionHistory.InitializeAsync(Users.ToArray(), CancellationToken.None);
                }

                if (Audit is not null)
                {
                    await Audit.InitializeAsync(Users.ToArray(), CancellationToken.None);
                }

                if (SalesReport is not null)
                {
                    await SalesReport.LoadReportCommand.ExecuteAsync(null);
                }

                if (Reports is not null)
                {
                    await Reports.LoadReportCommand.ExecuteAsync(null);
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
            OnPropertyChanged(nameof(CanManageBackups));
            OnPropertyChanged(nameof(CanViewCashSessionHistory));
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

                if (ShopProfile is not null)
                {
                    await ShopProfile.InitializeAsync(CancellationToken.None);
                }

                if (ShopLogo is not null)
                {
                    await ShopLogo.InitializeAsync(CancellationToken.None);
                }

                if (CashSessionHistory is not null)
                {
                    await CashSessionHistory.InitializeAsync(Users.ToArray(), CancellationToken.None);
                }

                if (Audit is not null)
                {
                    await Audit.InitializeAsync(Users.ToArray(), CancellationToken.None);
                }

                if (SalesReport is not null)
                {
                    await SalesReport.LoadReportCommand.ExecuteAsync(null);
                }

                if (Reports is not null)
                {
                    await Reports.LoadReportCommand.ExecuteAsync(null);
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
        SetupCompleteMessage = string.Empty;
        Users.Clear();
        OnPropertyChanged(nameof(SessionDisplayName));
        OnPropertyChanged(nameof(SessionRole));
        OnPropertyChanged(nameof(IsLoginRequired));
        OnPropertyChanged(nameof(IsPasswordChangeRequired));
        OnPropertyChanged(nameof(CanSell));
        OnPropertyChanged(nameof(CanManageUsers));
        OnPropertyChanged(nameof(CanManagePrinterSettings));
        OnPropertyChanged(nameof(CanManageBackups));
        OnPropertyChanged(nameof(CanViewCashSessionHistory));
        OnPropertyChanged(nameof(CanManageReferenceData));
        OnPropertyChanged(nameof(CanManageCatalog));
        OnPropertyChanged(nameof(CanViewCatalog));
        OnPropertyChanged(nameof(CanManageInventory));
        ReferenceData.Clear();
        PrinterSettings?.Clear();
        ShopProfile?.Clear();
        Backup?.Clear();
        ShopLogo?.Clear();
        CatalogProduct.Clear();
        ProductList.Clear();
        Inventory.Clear();
        PosCart.Clear();
        SalesOperations?.ClearSessionData();
        CashSessionHistory?.Clear();
        Audit?.Clear();
        SalesReport?.Clear();
        Reports?.Clear();
    }

    [RelayCommand]
    private void SignOut()
    {
        LockScreen();
        Username = string.Empty;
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
        OnIsSetupRequiredChangedCore();

    partial void OnShopNameChanged(string value) => RefreshSetupValidation();

    partial void OnUsernameChanged(string value) => RefreshSetupValidation();

    partial void OnDisplayNameChanged(string value) => RefreshSetupValidation();

    partial void OnPasswordChanged(string value)
    {
        RefreshSetupValidation();
        OnPropertyChanged(nameof(PasswordHasMinimumLength));
        OnPropertyChanged(nameof(PasswordsMatch));
    }

    partial void OnPasswordConfirmationChanged(string value)
    {
        RefreshSetupValidation();
        OnPropertyChanged(nameof(PasswordsMatch));
    }

    partial void OnSetupStepChanged(int value)
    {
        OnPropertyChanged(nameof(SetupStepText));
        OnPropertyChanged(nameof(IsSetupShopStep));
        OnPropertyChanged(nameof(IsSetupOwnerStep));
        RefreshSetupValidation();
    }

    public string SetupStepText =>
        SetupStep == 1 ? Strings.SetupStepOneOfTwo : Strings.SetupStepTwoOfTwo;

    public bool IsSetupShopStep => IsSetupRequired && SetupStep == 1;

    public bool IsSetupOwnerStep => IsSetupRequired && SetupStep == 2;

    private bool CanCreateOwner() => IsOwnerFormValid && !IsBusy;

    private bool IsOwnerFormValid =>
        IsSetupRequired
        && SetupStep == 2
        && ShopNameError.Length == 0
        && UsernameError.Length == 0
        && DisplayNameError.Length == 0
        && PasswordHasMinimumLength
        && PasswordsMatch;

    private static bool IsValidSetupUsername(string value)
    {
        var username = value.Trim();
        return username.Length is > 0 and <= 40
            && !username.Any(char.IsWhiteSpace);
    }

    private void RefreshSetupValidation()
    {
        OnPropertyChanged(nameof(ShopNameError));
        OnPropertyChanged(nameof(UsernameError));
        OnPropertyChanged(nameof(DisplayNameError));
        OnPropertyChanged(nameof(PasswordError));
        OnPropertyChanged(nameof(PasswordConfirmationError));
        OnPropertyChanged(nameof(SetupActionReason));
        CreateOwnerCommand.NotifyCanExecuteChanged();
    }

    private void OnIsSetupRequiredChangedCore()
    {
        OnPropertyChanged(nameof(IsLoginRequired));
        OnPropertyChanged(nameof(IsSetupShopStep));
        OnPropertyChanged(nameof(IsSetupOwnerStep));
        RefreshSetupValidation();
    }
}
