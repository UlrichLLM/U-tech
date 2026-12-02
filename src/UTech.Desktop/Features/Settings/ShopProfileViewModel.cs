using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using UTech.Application.Features.Identity;
using UTech.Application.Features.Settings;
using UTech.Desktop.Resources;

namespace UTech.Desktop.Features.Settings;

public sealed partial class ShopProfileViewModel(ShopProfileHandler handler) : ObservableObject
{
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
    private string _ticketFooter = string.Empty;

    [ObservableProperty]
    private int _maxSellerDiscountBp;

    public decimal MaxSellerDiscountPercent
    {
        get => MaxSellerDiscountBp / 100m;
        set
        {
            if (value is < 0 or > 100 || value * 100 != decimal.Truncate(value * 100))
            {
                return;
            }

            MaxSellerDiscountBp = decimal.ToInt32(value * 100);
        }
    }

    [ObservableProperty]
    private bool _allowNegativeStock;

    [ObservableProperty]
    private int _lowStockDefault;

    [ObservableProperty]
    private bool _isBusy;

    [ObservableProperty]
    private string _errorMessage = string.Empty;

    [ObservableProperty]
    private string _successMessage = string.Empty;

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

        Apply(result.Value);
    }

    public void Clear()
    {
        ShopName = string.Empty;
        Address = string.Empty;
        Phone = string.Empty;
        Nif = string.Empty;
        Stat = string.Empty;
        TicketFooter = string.Empty;
        MaxSellerDiscountBp = 0;
        AllowNegativeStock = false;
        LowStockDefault = 0;
        ErrorMessage = string.Empty;
        SuccessMessage = string.Empty;
    }

    [RelayCommand]
    private async Task SaveAsync()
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
            var result = await handler.SaveAsync(
                new ShopProfile(
                    ShopName,
                    Address,
                    Phone,
                    Nif,
                    Stat,
                    TicketFooter,
                    MaxSellerDiscountBp,
                    AllowNegativeStock,
                    LowStockDefault),
                CancellationToken.None);
            if (!result.IsSuccess)
            {
                ErrorMessage = result.Error.Message;
                return;
            }

            SuccessMessage = Strings.ShopProfileSaved;
        }
        finally
        {
            IsBusy = false;
        }
    }

    partial void OnMaxSellerDiscountBpChanged(int value) =>
        OnPropertyChanged(nameof(MaxSellerDiscountPercent));

    private void Apply(ShopProfile profile)
    {
        ShopName = profile.ShopName;
        Address = profile.Address ?? string.Empty;
        Phone = profile.Phone ?? string.Empty;
        Nif = profile.Nif ?? string.Empty;
        Stat = profile.Stat ?? string.Empty;
        TicketFooter = profile.TicketFooter ?? string.Empty;
        MaxSellerDiscountBp = profile.MaxSellerDiscountBp;
        AllowNegativeStock = profile.AllowNegativeStock;
        LowStockDefault = profile.LowStockDefault;
    }
}
