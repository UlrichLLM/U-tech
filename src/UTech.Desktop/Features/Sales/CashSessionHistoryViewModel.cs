using System.Collections.ObjectModel;
using System.Globalization;
using System.Text;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using UTech.Application.Features.Cash;
using UTech.Application.Features.Identity;
using UTech.Desktop.Resources;

namespace UTech.Desktop.Features.Sales;

public sealed partial class CashSessionHistoryViewModel(
    CashSessionHistoryHandler historyHandler) : ObservableObject
{
    private const int PageSize = 25;
    private static readonly CompositeFormat PageFormat = CompositeFormat.Parse(Strings.CashSessionHistoryPage);

    public ObservableCollection<UserSummary> Sellers { get; } = [];

    public ObservableCollection<CashSessionHistoryItem> Sessions { get; } = [];

    [ObservableProperty]
    private DateTime? _fromDate;

    [ObservableProperty]
    private DateTime? _toDate;

    [ObservableProperty]
    private long? _selectedSellerId;

    [ObservableProperty]
    private int _pageIndex;

    [ObservableProperty]
    private int _totalCount;

    [ObservableProperty]
    private bool _isBusy;

    [ObservableProperty]
    private string _errorMessage = string.Empty;

    public int TotalPages => Math.Max(1, (TotalCount + PageSize - 1) / PageSize);

    public string PageDescription => string.Format(
        CultureInfo.CurrentCulture,
        PageFormat,
        PageIndex + 1,
        TotalPages,
        TotalCount);

    public bool HasSessions => Sessions.Count > 0;

    public bool NoSessions => !HasSessions;

    public bool CanGoToPreviousPage => !IsBusy && PageIndex > 0;

    public bool CanGoToNextPage => !IsBusy && (PageIndex + 1) * PageSize < TotalCount;

    public async Task InitializeAsync(
        IReadOnlyList<UserSummary> users,
        CancellationToken cancellationToken)
    {
        Sellers.Clear();
        foreach (var user in users)
        {
            Sellers.Add(user);
        }

        await LoadPageAsync(cancellationToken);
    }

    public void Clear()
    {
        Sessions.Clear();
        Sellers.Clear();
        FromDate = null;
        ToDate = null;
        SelectedSellerId = null;
        PageIndex = 0;
        TotalCount = 0;
        ErrorMessage = string.Empty;
        NotifyStateChanged();
    }

    [RelayCommand]
    private async Task LoadAsync()
    {
        PageIndex = 0;
        await LoadPageAsync(CancellationToken.None);
    }

    [RelayCommand]
    private async Task ClearFiltersAsync()
    {
        FromDate = null;
        ToDate = null;
        SelectedSellerId = null;
        PageIndex = 0;
        await LoadPageAsync(CancellationToken.None);
    }

    [RelayCommand]
    private async Task PreviousPageAsync()
    {
        if (CanGoToPreviousPage)
        {
            PageIndex--;
            await LoadPageAsync(CancellationToken.None);
        }
    }

    [RelayCommand]
    private async Task NextPageAsync()
    {
        if (CanGoToNextPage)
        {
            PageIndex++;
            await LoadPageAsync(CancellationToken.None);
        }
    }

    private async Task LoadPageAsync(CancellationToken cancellationToken)
    {
        if (IsBusy)
        {
            return;
        }

        IsBusy = true;
        ErrorMessage = string.Empty;
        NotifyStateChanged();
        try
        {
            var result = await historyHandler.ListAsync(
                new CashSessionHistoryQuery(
                    FromDate is { } fromDate ? DateOnly.FromDateTime(fromDate) : null,
                    ToDate is { } toDate ? DateOnly.FromDateTime(toDate) : null,
                    SelectedSellerId,
                    PageIndex,
                    PageSize),
                cancellationToken);
            if (!result.IsSuccess)
            {
                ErrorMessage = result.Error.Message;
                return;
            }

            Sessions.Clear();
            foreach (var session in result.Value.Items)
            {
                Sessions.Add(session);
            }

            TotalCount = result.Value.TotalCount;
        }
        finally
        {
            IsBusy = false;
            NotifyStateChanged();
        }
    }

    private void NotifyStateChanged()
    {
        OnPropertyChanged(nameof(HasSessions));
        OnPropertyChanged(nameof(NoSessions));
        OnPropertyChanged(nameof(CanGoToPreviousPage));
        OnPropertyChanged(nameof(CanGoToNextPage));
        OnPropertyChanged(nameof(PageDescription));
        LoadCommand.NotifyCanExecuteChanged();
        PreviousPageCommand.NotifyCanExecuteChanged();
        NextPageCommand.NotifyCanExecuteChanged();
        ClearFiltersCommand.NotifyCanExecuteChanged();
    }

    partial void OnTotalCountChanged(int value) => NotifyStateChanged();

    partial void OnPageIndexChanged(int value) => NotifyStateChanged();

    partial void OnIsBusyChanged(bool value) => NotifyStateChanged();
}
