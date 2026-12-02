using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Globalization;
using System.Text;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using UTech.Application.Features.Identity;
using UTech.Application.Time;
using UTech.Desktop.Features.Sales;
using UTech.Desktop.Resources;
using UTech.Domain.Common;

namespace UTech.Desktop.Shell;

public sealed partial class ShellViewModel : ObservableObject
{
    private static readonly CompositeFormat CashOpenFormat = CompositeFormat.Parse(Strings.ShellCashOpen);
    private static readonly CompositeFormat PreviousCashOpenFormat =
        CompositeFormat.Parse(Strings.ShellCashOpenPrevious);

    private readonly NavigationService _navigationService;
    private readonly UserSession _userSession;
    private readonly SalesOperationsViewModel? _salesOperations;

    public ShellViewModel(
        NavigationService navigationService,
        UserSession userSession,
        SalesOperationsViewModel? salesOperations = null)
    {
        _navigationService = navigationService;
        _userSession = userSession;
        _salesOperations = salesOperations;
        if (_salesOperations is not null)
        {
            _salesOperations.PropertyChanged += OnSalesOperationsPropertyChanged;
        }
    }

    public ObservableCollection<NavigationItem> NavigationItems { get; } = [];

    public ObservableCollection<NavigationGroup> NavigationGroups { get; } = [];

    public string UserDisplayName => _userSession.User?.DisplayName ?? string.Empty;

    public string UserRoleText => _userSession.Role == UTech.Domain.Identity.Role.Owner
        ? Strings.OwnerRole
        : Strings.SellerRole;

    public string CashStatusText
    {
        get
        {
            if (_salesOperations?.RequiresPreviousSessionClosure == true)
            {
                return _salesOperations.CashSessionBusinessDate is { } previousDate
                    ? string.Format(
                        CultureInfo.CurrentCulture,
                        PreviousCashOpenFormat,
                        previousDate.ToString("dd/MM", CultureInfo.CurrentCulture))
                    : Strings.ShellCashOpenWithoutTime;
            }

            if (_salesOperations?.HasOpenCashSession != true)
            {
                return Strings.ShellCashClosed;
            }

            if (_salesOperations.CashSessionOpenedAtUtc is not { } openedAtUtc)
            {
                return Strings.ShellCashOpenWithoutTime;
            }

            return string.Format(
                CultureInfo.CurrentCulture,
                CashOpenFormat,
                BusinessClock.ToBusinessDateTime(
                    DateTime.SpecifyKind(openedAtUtc, DateTimeKind.Utc)).ToString("HH:mm", CultureInfo.CurrentCulture),
                MoneyFormatter.FormatAriary(_salesOperations.CashSessionOpeningFloatAr));
        }
    }

    [ObservableProperty]
    private NavigationPage? _currentPage;

    [ObservableProperty]
    private NavigationItem? _selectedNavigationItem;

    public string PageTitle => SelectedNavigationItem?.Label ?? string.Empty;

    public bool CanOpenCashier =>
        _salesOperations is not null
        && !_salesOperations.HasOpenCashSession
        && !_salesOperations.RequiresPreviousSessionClosure;

    public void OnSignedIn()
    {
        NavigationItems.Clear();
        foreach (var item in _navigationService.GetItems())
        {
            NavigationItems.Add(item);
        }

        NavigationGroups.Clear();
        foreach (var group in NavigationItems.GroupBy(item => item.GroupLabel))
        {
            NavigationGroups.Add(new NavigationGroup(group.Key, group.ToArray()));
        }

        OnPropertyChanged(nameof(UserDisplayName));
        OnPropertyChanged(nameof(UserRoleText));
        OnPropertyChanged(nameof(CashStatusText));
        OnPropertyChanged(nameof(PageTitle));
        NavigateTo(_navigationService.GetHomePage());
    }

    public void Clear()
    {
        NavigationItems.Clear();
        NavigationGroups.Clear();
        CurrentPage = null;
        SelectedNavigationItem = null;
        OnPropertyChanged(nameof(UserDisplayName));
        OnPropertyChanged(nameof(UserRoleText));
        OnPropertyChanged(nameof(CashStatusText));
        OnPropertyChanged(nameof(PageTitle));
    }

    [RelayCommand]
    private void Navigate(NavigationPage? page)
    {
        if (page is not null)
        {
            NavigateTo(page.Value);
        }
    }

    [RelayCommand]
    private void OpenCashier()
    {
        NavigateTo(NavigationPage.Cashier);
    }

    private void NavigateTo(NavigationPage page)
    {
        if (!_navigationService.CanNavigate(page))
        {
            return;
        }

        foreach (var item in NavigationItems)
        {
            item.IsActive = item.Page == page;
        }

        CurrentPage = page;
        SelectedNavigationItem = NavigationItems.FirstOrDefault(item => item.Page == page);
        OnPropertyChanged(nameof(PageTitle));
    }

    private void OnSalesOperationsPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName is nameof(SalesOperationsViewModel.HasOpenCashSession)
            or nameof(SalesOperationsViewModel.CashSessionOpenedAtUtc)
            or nameof(SalesOperationsViewModel.CashSessionOpeningFloatAr)
            or nameof(SalesOperationsViewModel.CashSessionBusinessDate)
            or nameof(SalesOperationsViewModel.RequiresPreviousSessionClosure)
            or nameof(SalesOperationsViewModel.OpeningFloatAr)
            or nameof(SalesOperationsViewModel.CashJournal))
        {
            OnPropertyChanged(nameof(CashStatusText));
            OnPropertyChanged(nameof(CanOpenCashier));
        }
    }
}
