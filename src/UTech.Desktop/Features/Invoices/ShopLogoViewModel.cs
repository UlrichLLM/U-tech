using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using UTech.Application.Features.Invoices;
using UTech.Desktop.Resources;

namespace UTech.Desktop.Features.Invoices;

public sealed partial class ShopLogoViewModel(ShopLogoHandler handler) : ObservableObject
{
    [ObservableProperty]
    private bool _hasLogo;

    [ObservableProperty]
    private bool _isBusy;

    [ObservableProperty]
    private string _errorMessage = string.Empty;

    [ObservableProperty]
    private string _successMessage = string.Empty;

    public string StatusMessage => HasLogo ? Strings.ShopLogoConfigured : Strings.ShopLogoMissing;

    public bool CanChooseLogo => !IsBusy;

    public bool CanRemoveLogo => HasLogo && !IsBusy;

    public async Task InitializeAsync(CancellationToken cancellationToken)
    {
        ErrorMessage = string.Empty;
        SuccessMessage = string.Empty;
        var result = await handler.GetAsync(cancellationToken);
        if (!result.IsSuccess)
        {
            ErrorMessage = result.Error.Message;
            return;
        }

        HasLogo = result.Value is { Length: > 0 };
    }

    public void Clear()
    {
        HasLogo = false;
        IsBusy = false;
        ErrorMessage = string.Empty;
        SuccessMessage = string.Empty;
    }

    partial void OnHasLogoChanged(bool value)
    {
        OnPropertyChanged(nameof(StatusMessage));
        OnPropertyChanged(nameof(CanRemoveLogo));
    }

    partial void OnIsBusyChanged(bool value)
    {
        OnPropertyChanged(nameof(CanChooseLogo));
        OnPropertyChanged(nameof(CanRemoveLogo));
    }

    public async Task SaveLogoAsync(byte[] logoBytes)
    {
        if (IsBusy)
        {
            return;
        }

        IsBusy = true;
        ErrorMessage = string.Empty;
        SuccessMessage = string.Empty;
        try
        {
            var result = await handler.SaveAsync(logoBytes, CancellationToken.None);
            if (!result.IsSuccess)
            {
                ErrorMessage = result.Error.Message;
                return;
            }

            HasLogo = true;
            SuccessMessage = Strings.ShopLogoSaved;
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    private async Task RemoveAsync()
    {
        if (IsBusy || !HasLogo)
        {
            return;
        }

        IsBusy = true;
        ErrorMessage = string.Empty;
        SuccessMessage = string.Empty;
        try
        {
            var result = await handler.SaveAsync(null, CancellationToken.None);
            if (!result.IsSuccess)
            {
                ErrorMessage = result.Error.Message;
                return;
            }

            HasLogo = false;
            SuccessMessage = Strings.ShopLogoRemoved;
        }
        finally
        {
            IsBusy = false;
        }
    }
}
