using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using UTech.Application.Features.Sales;
using UTech.Desktop.Resources;
using UTech.Domain.Sales;

namespace UTech.Desktop.Features.Sales;

public sealed partial class PaymentEntryViewModel : ObservableObject
{
    private readonly Action _changed;
    private long _selectedMethodId;
    private long _amountAr;
    private long? _tenderedAr;
    private string _reference = string.Empty;

    internal PaymentEntryViewModel(
        IReadOnlyList<PaymentMethodOption> methods,
        long selectedMethodId,
        long amountAr,
        Action changed)
    {
        Methods = methods;
        _selectedMethodId = selectedMethodId;
        _amountAr = amountAr;
        _tenderedAr = Method?.IsCash == true ? amountAr : null;
        _changed = changed;
    }

    public IReadOnlyList<PaymentMethodOption> Methods { get; }

    public PaymentMethodOption? Method => Methods.FirstOrDefault(method => method.Id == SelectedMethodId);

    public long SelectedMethodId
    {
        get => _selectedMethodId;
        set
        {
            if (SetProperty(ref _selectedMethodId, value))
            {
                if (Method?.IsCash != true)
                {
                    TenderedAr = null;
                }
                else if (TenderedAr is null)
                {
                    TenderedAr = AmountAr;
                }

                OnPropertyChanged(nameof(Method));
                OnPropertyChanged(nameof(IsCash));
                OnPropertyChanged(nameof(RequiresReference));
                _changed();
            }
        }
    }

    public long AmountAr
    {
        get => _amountAr;
        set
        {
            var previousAmount = _amountAr;
            if (SetProperty(ref _amountAr, value))
            {
                if (Method?.IsCash == true && TenderedAr == previousAmount)
                {
                    TenderedAr = value;
                }

                _changed();
            }
        }
    }

    public long? TenderedAr
    {
        get => _tenderedAr;
        set
        {
            if (SetProperty(ref _tenderedAr, value))
            {
                OnPropertyChanged(nameof(ChangeAr));
                _changed();
            }
        }
    }

    public string Reference
    {
        get => _reference;
        set
        {
            if (SetProperty(ref _reference, value))
            {
                _changed();
            }
        }
    }

    public bool IsCash => Method?.IsCash == true;

    public bool RequiresReference => Method?.RequiresReference == true;

    public long ChangeAr => IsCash && TenderedAr is { } tendered && tendered >= AmountAr
        ? tendered - AmountAr
        : 0;
}

public sealed partial class PaymentDialogViewModel : ObservableObject
{
    private readonly IReadOnlyList<PaymentMethodOption> _methods;

    public PaymentDialogViewModel(long totalAr, IReadOnlyList<PaymentMethodOption> methods)
    {
        TotalAr = totalAr;
        _methods = methods;
        Entries.CollectionChanged += (_, _) => Recalculate();
        if (methods.Count > 0)
        {
            AddPayment();
        }
    }

    public ObservableCollection<PaymentEntryViewModel> Entries { get; } = [];

    public long TotalAr { get; }

    public long RemainingAr
    {
        get
        {
            var remaining = (Int128)TotalAr - SumAllocatedAr;
            return remaining <= 0 ? 0 : remaining > long.MaxValue ? long.MaxValue : (long)remaining;
        }
    }

    public Int128 SumAllocatedAr => Entries.Aggregate(
        (Int128)0,
        (sum, entry) => sum + entry.AmountAr);

    [ObservableProperty]
    private string _errorMessage = string.Empty;

    [ObservableProperty]
    private bool _issueInvoice;

    public IReadOnlyList<SalePayment> Payments { get; private set; } = [];

    [RelayCommand]
    private void AddPayment()
    {
        if (_methods.Count == 0)
        {
            ErrorMessage = Strings.PaymentNoMethods;
            return;
        }

        var method = _methods.FirstOrDefault(item => item.IsCash) ?? _methods[0];
        var entry = new PaymentEntryViewModel(_methods, method.Id, RemainingAr, Recalculate);
        Entries.Add(entry);
    }

    [RelayCommand]
    private void RemovePayment(PaymentEntryViewModel? entry)
    {
        if (entry is not null)
        {
            Entries.Remove(entry);
        }
    }

    public bool TryConfirm()
    {
        var methods = _methods.ToDictionary(method => method.Id);
        var inputs = Entries.Select(entry =>
        {
            var method = methods.GetValueOrDefault(entry.SelectedMethodId);
            return new PaymentAllocationInput(
                entry.SelectedMethodId,
                method?.IsCash ?? false,
                method?.RequiresReference ?? false,
                method?.IsActive ?? false,
                entry.AmountAr,
                entry.TenderedAr,
                entry.Reference);
        }).ToArray();
        var result = PaymentAllocationCalculator.Calculate(TotalAr, inputs);
        if (!result.IsSuccess)
        {
            ErrorMessage = result.Error.Message;
            return false;
        }

        Payments = result.Value.Payments.Select(payment => new SalePayment(
            payment.PaymentMethodId,
            payment.AmountAr,
            payment.TenderedAr,
            payment.Reference)).ToArray();
        ErrorMessage = string.Empty;
        return true;
    }

    private void Recalculate()
    {
        OnPropertyChanged(nameof(RemainingAr));
        OnPropertyChanged(nameof(SumAllocatedAr));
        foreach (var entry in Entries)
        {
            entry.PropertyChanged -= OnEntryPropertyChanged;
            entry.PropertyChanged += OnEntryPropertyChanged;
        }
    }

    private void OnEntryPropertyChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
    {
        OnPropertyChanged(nameof(RemainingAr));
        if (sender is PaymentEntryViewModel && e.PropertyName == nameof(PaymentEntryViewModel.AmountAr))
        {
            OnPropertyChanged(nameof(SumAllocatedAr));
        }
    }
}
