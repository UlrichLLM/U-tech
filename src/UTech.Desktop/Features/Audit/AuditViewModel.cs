using System.Collections.ObjectModel;
using System.Globalization;
using System.Text;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using UTech.Application.Features.Audit;
using UTech.Application.Features.Identity;
using UTech.Desktop.Resources;

namespace UTech.Desktop.Features.Audit;

public sealed partial class AuditViewModel(AuditLogHandler handler) : ObservableObject
{
    private const int PageSize = 25;
    private static readonly CompositeFormat PageFormat = CompositeFormat.Parse(Strings.AuditPage);

    public ObservableCollection<UserSummary> Users { get; } = [];

    public ObservableCollection<AuditLogItem> Entries { get; } = [];

    [ObservableProperty]
    private DateTime? _fromDate;

    [ObservableProperty]
    private DateTime? _toDate;

    [ObservableProperty]
    private long? _selectedUserId;

    [ObservableProperty]
    private string _actionFilter = string.Empty;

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

    public bool HasEntries => Entries.Count > 0;

    public bool NoEntries => !HasEntries;

    public bool CanGoToPreviousPage => !IsBusy && PageIndex > 0;

    public bool CanGoToNextPage => !IsBusy && (PageIndex + 1) * PageSize < TotalCount;

    public async Task InitializeAsync(
        IReadOnlyList<UserSummary> users,
        CancellationToken cancellationToken)
    {
        Users.Clear();
        foreach (var user in users)
        {
            Users.Add(user);
        }

        await LoadPageAsync(cancellationToken);
    }

    public void Clear()
    {
        Users.Clear();
        Entries.Clear();
        FromDate = null;
        ToDate = null;
        SelectedUserId = null;
        ActionFilter = string.Empty;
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
        SelectedUserId = null;
        ActionFilter = string.Empty;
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
            var result = await handler.ListAsync(
                new AuditLogQuery(
                    FromDate is { } fromDate ? DateOnly.FromDateTime(fromDate) : null,
                    ToDate is { } toDate ? DateOnly.FromDateTime(toDate) : null,
                    SelectedUserId,
                    ActionFilter,
                    PageIndex,
                    PageSize),
                cancellationToken);
            if (!result.IsSuccess)
            {
                ErrorMessage = result.Error.Message;
                return;
            }

            Entries.Clear();
            foreach (var entry in result.Value.Items)
            {
                Entries.Add(entry);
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
        OnPropertyChanged(nameof(HasEntries));
        OnPropertyChanged(nameof(NoEntries));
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
