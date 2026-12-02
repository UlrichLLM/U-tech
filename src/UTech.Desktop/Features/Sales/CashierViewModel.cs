using System.ComponentModel;
using System.Globalization;
using System.Text;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using UTech.Application.Features.Identity;
using UTech.Desktop.Features.Catalog;
using UTech.Desktop.Features.Identity;
using UTech.Desktop.Resources;
using UTech.Desktop.Shell;
using UTech.Domain.Identity;

namespace UTech.Desktop.Features.Sales;

public sealed partial class CashierViewModel : ObservableObject
{
    private static readonly CompositeFormat CashCloseStepFormat = CompositeFormat.Parse(Strings.CashierCloseStep);

    private readonly ShellViewModel _shell;
    private readonly UserSession _userSession;
    private readonly SignInHandler _signInHandler;

    public CashierViewModel(
        ProductListViewModel productList,
        PosCartViewModel posCart,
        SalesOperationsViewModel salesOperations,
        ShellViewModel shell,
        UserSession userSession,
        SignInHandler signInHandler)
    {
        ProductList = productList;
        PosCart = posCart;
        SalesOperations = salesOperations;
        _shell = shell;
        _userSession = userSession;
        _signInHandler = signInHandler;
        ProductList.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName is nameof(ProductListViewModel.SearchText)
                or nameof(ProductListViewModel.IsEmpty))
            {
                OnPropertyChanged(nameof(HasSearchResultsEmpty));
            }
        };
        PosCart.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(PosCartViewModel.GlobalDiscountBasisPoints))
            {
                OnPropertyChanged(nameof(GlobalDiscountPercent));
            }
        };
        SalesOperations.PropertyChanged += OnSalesOperationsPropertyChanged;
        SalesOperations.HeldCarts.CollectionChanged += (_, _) =>
            OnPropertyChanged(nameof(CanHoldCart));
        PosCart.Lines.CollectionChanged += (_, _) =>
        {
            OnPropertyChanged(nameof(CanHoldCart));
            if (PosCart.IsEmpty)
            {
                IsDiscountAuthorized = false;
                DiscountOwnerPassword = string.Empty;
            }
        };
    }

    public ProductListViewModel ProductList { get; }

    public PosCartViewModel PosCart { get; }

    public SalesOperationsViewModel SalesOperations { get; }

    public bool IsCashSessionClosed => !SalesOperations.HasOpenCashSession;

    public bool HasSearchResultsEmpty =>
        ProductList.IsEmpty && !string.IsNullOrWhiteSpace(ProductList.SearchText);

    public bool IsDiscountEntryVisible => IsOwner || IsDiscountAuthorized;

    public bool IsSellerDiscountAuthorizationVisible => IsSeller && !IsDiscountAuthorized;

    public decimal GlobalDiscountPercent
    {
        get => PosCart.GlobalDiscountBasisPoints / 100m;
        set
        {
            if (value is < 0 or > 100 || value * 100 != decimal.Truncate(value * 100))
            {
                return;
            }

            var basisPoints = decimal.ToInt32(value * 100);
            if (PosCart.GlobalDiscountBasisPoints != basisPoints)
            {
                PosCart.GlobalDiscountBasisPoints = basisPoints;
                OnPropertyChanged();
            }
        }
    }

    partial void OnCashCloseStepChanged(int value)
    {
        OnPropertyChanged(nameof(IsCashCloseStepOne));
        OnPropertyChanged(nameof(IsCashCloseStepTwo));
        OnPropertyChanged(nameof(IsCashCloseStepThree));
        OnPropertyChanged(nameof(IsCashCloseStepNotThree));
        OnPropertyChanged(nameof(CanGoToPreviousCashCloseStep));
        OnPropertyChanged(nameof(CanGoToNextCashCloseStep));
        OnPropertyChanged(nameof(CashCloseStepTitle));
    }

    public bool IsOwner => CanOwnerEditDiscount(_userSession.Role);

    public bool IsSeller => ShouldRequestOwnerDiscountAuthorization(_userSession.Role);

    public bool CanHoldCart =>
        SalesOperations.CanHoldCart && CanHoldAnotherCart(SalesOperations.HeldCarts.Count);

    public const int MaximumHeldCarts = 5;

    public static bool CanHoldAnotherCart(int heldCartCount) =>
        heldCartCount is >= 0 and < MaximumHeldCarts;

    public static bool CanOwnerEditDiscount(Role role) => role == Role.Owner;

    public static bool ShouldRequestOwnerDiscountAuthorization(Role role) => role == Role.Seller;

    public static bool IsValidDiscountOwner(Role role, bool mustChangePassword) =>
        role == Role.Owner && !mustChangePassword;

    public bool IsCashCloseStepOne => CashCloseStep == 1;

    public bool IsCashCloseStepTwo => CashCloseStep == 2;

    public bool IsCashCloseStepThree => CashCloseStep == 3;

    public bool IsCashCloseStepNotThree => CashCloseStep < 3;

    public bool CanGoToPreviousCashCloseStep => CashCloseStep > 1;

    public bool CanGoToNextCashCloseStep =>
        !SalesOperations.IsBusy
        && CashCloseStep < 3
        && (CashCloseStep != 1 || SalesOperations.IsCashDenominationCountValid);

    public string CashCloseStepTitle => string.Format(
        CultureInfo.CurrentCulture,
        CashCloseStepFormat,
        CashCloseStep);

    public static int MoveCashCloseStep(int currentStep, int direction) =>
        Math.Clamp(currentStep + Math.Sign(direction), 1, 3);

    public void RefreshRole()
    {
        OnPropertyChanged(nameof(IsOwner));
        OnPropertyChanged(nameof(IsSeller));
        OnPropertyChanged(nameof(IsDiscountEntryVisible));
        OnPropertyChanged(nameof(IsSellerDiscountAuthorizationVisible));
    }

    [ObservableProperty]
    private bool _isCashMovementPanelOpen;

    [ObservableProperty]
    private bool _isCashClosePanelOpen;

    [ObservableProperty]
    private int _cashCloseStep = 1;

    [ObservableProperty]
    private string _discountAuthorizationMessage = string.Empty;

    [ObservableProperty]
    private string _discountOwnerUsername = string.Empty;

    [ObservableProperty]
    private string _discountOwnerPassword = string.Empty;

    [ObservableProperty]
    private bool _isDiscountAuthorizationRequested;

    [ObservableProperty]
    private bool _isDiscountAuthorized;

    [RelayCommand]
    private void RequestDiscountAuthorization()
    {
        IsDiscountAuthorizationRequested = true;
        DiscountAuthorizationMessage = string.Empty;
    }

    [RelayCommand]
    private async Task AuthorizeDiscountAsync()
    {
        var result = await _signInHandler.ExecuteAsync(
            new SignInCommand(DiscountOwnerUsername, DiscountOwnerPassword),
            CancellationToken.None);
        DiscountOwnerPassword = string.Empty;
        if (!result.IsSuccess)
        {
            DiscountAuthorizationMessage = AuthenticationErrorMessageFormatter.Format(result.Error);
            return;
        }

        if (!IsValidDiscountOwner(result.Value.Role, result.Value.MustChangePassword))
        {
            DiscountAuthorizationMessage = Strings.CashierOwnerAuthorizationRequired;
            return;
        }

        IsDiscountAuthorized = true;
        IsDiscountAuthorizationRequested = false;
        DiscountOwnerUsername = string.Empty;
        DiscountAuthorizationMessage = Strings.CashierOwnerDiscountAuthorized;
    }

    [RelayCommand]
    private void OpenCashMovementPanel()
    {
        IsCashMovementPanelOpen = !IsCashMovementPanelOpen;
    }

    [RelayCommand]
    private void OpenCashClosePanel()
    {
        _shell.NavigateCommand.Execute(NavigationPage.Cashier);
        CashCloseStep = 1;
        IsCashClosePanelOpen = true;
    }

    [RelayCommand]
    private void CloseCashClosePanel()
    {
        IsCashClosePanelOpen = false;
    }

    [RelayCommand]
    private void PreviousCashCloseStep()
    {
        CashCloseStep = MoveCashCloseStep(CashCloseStep, -1);
    }

    [RelayCommand]
    private async Task NextCashCloseStepAsync()
    {
        if (CashCloseStep == 1 && !SalesOperations.IsCashDenominationCountValid)
        {
            return;
        }

        if (CashCloseStep == 2)
        {
            await SalesOperations.RefreshCashClosePreviewCommand.ExecuteAsync(null);
            if (!SalesOperations.HasCashClosePreview)
            {
                return;
            }
        }

        CashCloseStep = MoveCashCloseStep(CashCloseStep, 1);
    }

    [RelayCommand]
    private Task CalculateCashClosePreviewAsync() =>
        SalesOperations.RefreshCashClosePreviewCommand.ExecuteAsync(null);

    [RelayCommand]
    private async Task ConfirmCashCloseAsync()
    {
        await SalesOperations.CloseCashSessionCommand.ExecuteAsync(null);
        if (!SalesOperations.HasOpenCashSession)
        {
            IsCashClosePanelOpen = false;
        }
    }

    [RelayCommand]
    private void OpenCashJournal()
    {
        _shell.NavigateCommand.Execute(NavigationPage.CashJournal);
    }

    [RelayCommand]
    private void OpenPrinterSettings()
    {
        _shell.NavigateCommand.Execute(NavigationPage.Settings);
    }

    private void OnSalesOperationsPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(SalesOperationsViewModel.HasOpenCashSession))
        {
            OnPropertyChanged(nameof(IsCashSessionClosed));
        }

        if (e.PropertyName == nameof(SalesOperationsViewModel.IsCashDenominationCountValid))
        {
            OnPropertyChanged(nameof(CanGoToNextCashCloseStep));
        }

        if (e.PropertyName == nameof(SalesOperationsViewModel.IsBusy))
        {
            OnPropertyChanged(nameof(CanGoToNextCashCloseStep));
        }

        if (e.PropertyName == nameof(SalesOperationsViewModel.CanHoldCart))
        {
            OnPropertyChanged(nameof(CanHoldCart));
        }
    }

    partial void OnIsDiscountAuthorizedChanged(bool value)
    {
        OnPropertyChanged(nameof(IsDiscountEntryVisible));
        OnPropertyChanged(nameof(IsSellerDiscountAuthorizationVisible));
    }
}
