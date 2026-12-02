using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.Globalization;
using System.Text;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using UTech.Application.Abstractions;
using UTech.Application.Features.Cash;
using UTech.Application.Features.Identity;
using UTech.Application.Features.Invoices;
using UTech.Application.Features.Printing;
using UTech.Application.Features.Sales;
using UTech.Desktop.Resources;
using UTech.Domain.Cash;
using UTech.Domain.Common;
using UTech.Domain.Identity;

namespace UTech.Desktop.Features.Sales;

public sealed partial class SalesOperationsViewModel : ObservableObject
{
    private const int SalesHistoryPageSize = 25;
    private static readonly CompositeFormat PreviousSessionWarningFormat =
        CompositeFormat.Parse(Strings.CashPreviousSessionWarning);
    private static readonly CompositeFormat SalesHistoryPageFormat =
        CompositeFormat.Parse(Strings.SalesHistoryPage);

    private readonly OpenCashSessionHandler _cashSessionHandler;
    private readonly CloseCashSessionHandler _closeCashSessionHandler;
    private readonly RecordCashMovementHandler _cashMovementHandler;
    private readonly CashJournalHandler _cashJournalHandler;
    private readonly CashRemittanceHandler _cashRemittanceHandler;
    private readonly CompleteSaleHandler _completeSaleHandler;
    private readonly PrintSaleReceiptHandler _printSaleReceiptHandler;
    private readonly PrintCashReportHandler _printCashReportHandler;
    private readonly IssueInvoiceHandler _issueInvoiceHandler;
    private readonly IInvoiceFileDelivery _invoiceFileDelivery;
    private readonly ListPaymentMethodsHandler _paymentMethodsHandler;
    private readonly HoldCartHandler _holdCartHandler;
    private readonly ResumeHeldCartHandler _resumeHeldCartHandler;
    private readonly CancelSaleHandler _cancelSaleHandler;
    private readonly SalesHistoryHandler _salesHistoryHandler;
    private readonly ListUsersHandler _listUsersHandler;
    private readonly HeldCartStore _heldCartStore;
    private readonly UTech.Application.Abstractions.ICurrentUser _currentUser;
    private readonly IBusinessClock _businessClock;
    private readonly PosCartViewModel _posCart;

    public SalesOperationsViewModel(
        OpenCashSessionHandler cashSessionHandler,
        CloseCashSessionHandler closeCashSessionHandler,
        RecordCashMovementHandler cashMovementHandler,
        CashJournalHandler cashJournalHandler,
        CashRemittanceHandler cashRemittanceHandler,
        CompleteSaleHandler completeSaleHandler,
        PrintSaleReceiptHandler printSaleReceiptHandler,
        IssueInvoiceHandler issueInvoiceHandler,
        IInvoiceFileDelivery invoiceFileDelivery,
        ListPaymentMethodsHandler paymentMethodsHandler,
        HoldCartHandler holdCartHandler,
        ResumeHeldCartHandler resumeHeldCartHandler,
        CancelSaleHandler cancelSaleHandler,
        SalesHistoryHandler salesHistoryHandler,
        ListUsersHandler listUsersHandler,
        HeldCartStore heldCartStore,
        UTech.Application.Abstractions.ICurrentUser currentUser,
        PosCartViewModel posCart,
        PrintCashReportHandler printCashReportHandler,
        IBusinessClock businessClock)
    {
        _cashSessionHandler = cashSessionHandler;
        _closeCashSessionHandler = closeCashSessionHandler;
        _cashMovementHandler = cashMovementHandler;
        _cashJournalHandler = cashJournalHandler;
        _cashRemittanceHandler = cashRemittanceHandler;
        _completeSaleHandler = completeSaleHandler;
        _printSaleReceiptHandler = printSaleReceiptHandler;
        _issueInvoiceHandler = issueInvoiceHandler;
        _invoiceFileDelivery = invoiceFileDelivery;
        _paymentMethodsHandler = paymentMethodsHandler;
        _holdCartHandler = holdCartHandler;
        _resumeHeldCartHandler = resumeHeldCartHandler;
        _cancelSaleHandler = cancelSaleHandler;
        _salesHistoryHandler = salesHistoryHandler;
        _listUsersHandler = listUsersHandler;
        _heldCartStore = heldCartStore;
        _currentUser = currentUser;
        _posCart = posCart;
        _printCashReportHandler = printCashReportHandler;
        _businessClock = businessClock;
        _posCart.Lines.CollectionChanged += OnCartLinesChanged;
        foreach (var denomination in CashDenominationCalculator.BanknoteDenominationsAr)
        {
            var count = new CashDenominationCountViewModel(denomination);
            count.PropertyChanged += (_, _) => RecalculateCountedCash();
            CashDenominationCounts.Add(count);
        }

        HeldCarts.CollectionChanged += (_, _) =>
        {
            OnPropertyChanged(nameof(HasHeldCarts));
            OnPropertyChanged(nameof(NoHeldCarts));
            OnPropertyChanged(nameof(CanHoldCart));
            HoldCurrentCartCommand.NotifyCanExecuteChanged();
        };
        Sales.CollectionChanged += (_, _) =>
        {
            OnPropertyChanged(nameof(HasSales));
            OnPropertyChanged(nameof(NoSales));
        };
        PendingCashRemittances.CollectionChanged += (_, _) =>
        {
            OnPropertyChanged(nameof(PendingCashRemittanceCount));
            OnPropertyChanged(nameof(HasPendingCashRemittances));
        };
    }

    public ObservableCollection<HeldCart> HeldCarts { get; } = [];

    public ObservableCollection<PaymentMethodOption> PaymentMethods { get; } = [];

    public ObservableCollection<UserSummary> Sellers { get; } = [];

    public ObservableCollection<SaleHistoryItem> Sales { get; } = [];

    public ObservableCollection<SaleHistoryLine> SelectedSaleLines { get; } = [];

    public ObservableCollection<SaleHistoryPayment> SelectedSalePayments { get; } = [];

    public ObservableCollection<CashJournalSale> CashJournalSales { get; } = [];

    public ObservableCollection<CashDenominationCountViewModel> CashDenominationCounts { get; } = [];

    public ObservableCollection<PendingCashRemittance> PendingCashRemittances { get; } = [];

    [ObservableProperty]
    private bool _hasOpenCashSession;

    [ObservableProperty]
    private bool _requiresPreviousSessionClosure;

    [ObservableProperty]
    private DateTime? _cashSessionOpenedAtUtc;

    [ObservableProperty]
    private long _cashSessionOpeningFloatAr;

    [ObservableProperty]
    private DateOnly? _cashSessionBusinessDate;

    [ObservableProperty]
    private long _openingFloatAr;

    [ObservableProperty]
    private long _floatLeftAr;

    [ObservableProperty]
    private long _cashMovementAmountAr;

    [ObservableProperty]
    private string _cashMovementReason = string.Empty;

    [ObservableProperty]
    private string _cashRemittanceSlipText = string.Empty;

    [ObservableProperty]
    private CashRemittanceSlip? _cashRemittanceSlip;

    [ObservableProperty]
    private string _varianceReason = string.Empty;

    [ObservableProperty]
    private CashDueSummary? _cashClosePreview;

    [ObservableProperty]
    private CashJournalSummary? _cashJournal;

    [ObservableProperty]
    private string _ticketFilter = string.Empty;

    [ObservableProperty]
    private DateTime? _fromDate;

    [ObservableProperty]
    private DateTime? _toDate;

    [ObservableProperty]
    private UserSummary? _selectedSeller;

    [ObservableProperty]
    private SaleHistoryItem? _selectedSale;

    [ObservableProperty]
    private int _salesHistoryPageIndex;

    [ObservableProperty]
    private int _salesHistoryTotalCount;

    [ObservableProperty]
    private long? _currentSaleId;

    [ObservableProperty]
    private string _currentTicketNumber = string.Empty;

    [ObservableProperty]
    private string _cancellationReason = string.Empty;

    [ObservableProperty]
    private long _refundPaymentMethodId = 1;

    [ObservableProperty]
    private string _errorMessage = string.Empty;

    [ObservableProperty]
    private string _successMessage = string.Empty;

    [ObservableProperty]
    private string _receiptPreviewText = string.Empty;

    [ObservableProperty]
    private string _invoiceErrorMessage = string.Empty;

    [ObservableProperty]
    private bool _hasInvoiceRetry;

    [ObservableProperty]
    private bool _showPrinterSettingsAction;

    [ObservableProperty]
    private bool _isBusy;

    public bool CanViewHistory =>
        !_currentUser.MustChangePassword
        && Permissions.For(_currentUser.Role).Contains(Permission.ViewSalesHistory);

    public bool CanViewCurrentCashJournal =>
        !_currentUser.MustChangePassword
        && Permissions.For(_currentUser.Role).Contains(Permission.ViewCurrentCashJournal);

    public bool CanConfirmRemittances =>
        !_currentUser.MustChangePassword
        && Permissions.For(_currentUser.Role).Contains(Permission.ConfirmRemittance);

    public bool CanCancelSale =>
        !_currentUser.MustChangePassword
        && Permissions.For(_currentUser.Role).Contains(Permission.CancelSale);

    public bool CanReprintCurrentTicket =>
        CurrentSaleId is > 0
        && !_currentUser.MustChangePassword
        && Permissions.For(_currentUser.Role).Contains(Permission.ReprintCurrentTicket);

    public bool CanStartReprintCurrentTicket => CanReprintCurrentTicket && !IsBusy;

    public bool HasReceiptPreview => ReceiptPreviewText.Length > 0;

    public bool CanRetryInvoice => HasInvoiceRetry && !IsBusy;

    public bool CanOpenPrinterSettings =>
        ShowPrinterSettingsAction
        && !_currentUser.MustChangePassword
        && Permissions.For(_currentUser.Role).Contains(Permission.ManageShopSettings);

    public bool CanHoldCart =>
        !_posCart.IsEmpty
        && CashierViewModel.CanHoldAnotherCart(HeldCarts.Count)
        && !IsBusy;

    public bool CanCheckout => HasOpenCashSession && !_posCart.IsEmpty && !IsBusy;

    public bool CanOpenCashSession =>
        !HasOpenCashSession && !RequiresPreviousSessionClosure && !IsBusy;

    public bool CanPreviewCashClose =>
        (HasOpenCashSession || RequiresPreviousSessionClosure) && !IsBusy;

    public bool CanCloseCashSession =>
        CanPreviewCashClose && CashClosePreview is not null && IsCashDenominationCountValid;

    public long CountedCashAr { get; private set; }

    public bool IsCashDenominationCountValid { get; private set; } = true;

    public bool HasInvalidCashDenominationCount => !IsCashDenominationCountValid;

    public bool CanRecordCashMovement =>
        HasOpenCashSession
        && !IsBusy
        && CashMovementAmountAr > 0
        && CashMovementReason.Trim().Length is >= 5 and <= 250;

    public bool HasClosableCashSession =>
        HasOpenCashSession || RequiresPreviousSessionClosure;

    public string PreviousSessionWarningText =>
        !RequiresPreviousSessionClosure
            ? string.Empty
            : CashSessionBusinessDate is { } date
                ? string.Format(
                    CultureInfo.CurrentCulture,
                    PreviousSessionWarningFormat,
                    date.ToString("dd/MM", CultureInfo.CurrentCulture))
                : Strings.CashPreviousDaySessionRequired;

    public bool HasCashClosePreview => CashClosePreview is not null;

    public bool HasCashJournal => CashJournal is not null;

    public bool HasCashRemittanceSlip => CashRemittanceSlipText.Length > 0;

    public bool CanPrintCashRemittanceSlip =>
        CashRemittanceSlip is not null
        && !IsBusy
        && !_currentUser.MustChangePassword
        && Permissions.For(_currentUser.Role).Contains(Permission.ManageCashSession);

    public bool CanPrintCashDailySummary =>
        CashJournal is not null
        && CanViewCurrentCashJournal
        && !IsBusy;

    public int PendingCashRemittanceCount => PendingCashRemittances.Count;

    public bool HasPendingCashRemittances => PendingCashRemittanceCount > 0;

    public bool NoCashJournal => CashJournal is null;

    public bool HasCancelledCashSales => CashJournal is { CancelledCashSalesAr: > 0 };

    public bool HasHeldCarts => HeldCarts.Count > 0;

    public bool NoHeldCarts => !HasHeldCarts;

    public bool HasSales => Sales.Count > 0;

    public bool NoSales => !HasSales;

    public int SalesHistoryPageCount =>
        Math.Max(1, (SalesHistoryTotalCount + SalesHistoryPageSize - 1) / SalesHistoryPageSize);

    public string SalesHistoryPageDescription => string.Format(
        CultureInfo.CurrentCulture,
        SalesHistoryPageFormat,
        SalesHistoryPageIndex + 1,
        SalesHistoryPageCount,
        SalesHistoryTotalCount);

    public bool CanGoToPreviousSalesHistoryPage =>
        SalesHistoryPageIndex > 0 && !IsBusy;

    public bool CanGoToNextSalesHistoryPage =>
        (SalesHistoryPageIndex + 1) * SalesHistoryPageSize < SalesHistoryTotalCount
        && !IsBusy;

    public async Task InitializeAsync(CancellationToken cancellationToken)
    {
        HeldCarts.Clear();
        foreach (var cart in _heldCartStore.List())
        {
            HeldCarts.Add(cart);
        }

        var session = await _cashSessionHandler.GetSessionStatusAsync(cancellationToken);
        if (!session.IsSuccess)
        {
            ErrorMessage = session.Error.Message;
            return;
        }

        ApplySessionStatus(session.Value);
        var closeSnapshot = await _closeCashSessionHandler.GetSnapshotAsync(cancellationToken);
        if (!closeSnapshot.IsSuccess)
        {
            ErrorMessage = closeSnapshot.Error.Message;
            return;
        }

        await LoadCurrentCashJournalAsync(cancellationToken);
        await LoadPendingCashRemittancesAsync(cancellationToken);
        CashClosePreview = null;
        if (closeSnapshot.Value is { } snapshot)
        {
            ResetCashDenominationCounts();
            FloatLeftAr = snapshot.OpeningFloatAr;
            VarianceReason = string.Empty;
        }
        else
        {
            ResetCashDenominationCounts();
            FloatLeftAr = 0;
            VarianceReason = string.Empty;
        }

        var methods = await _paymentMethodsHandler.ExecuteAsync(cancellationToken);
        if (!methods.IsSuccess)
        {
            ErrorMessage = methods.Error.Message;
            return;
        }

        PaymentMethods.Clear();
        foreach (var method in methods.Value)
        {
            PaymentMethods.Add(method);
        }

        if (PaymentMethods.FirstOrDefault(method => method.IsCash) is { } cash)
        {
            RefundPaymentMethodId = cash.Id;
        }

        if (CanViewHistory)
        {
            var users = await _listUsersHandler.ExecuteAsync(cancellationToken);
            if (!users.IsSuccess)
            {
                ErrorMessage = users.Error.Message;
                return;
            }

            Sellers.Clear();
            foreach (var seller in users.Value)
            {
                Sellers.Add(seller);
            }

            await LoadHistoryAsync(cancellationToken);
        }

        OnPropertyChanged(nameof(CanViewHistory));
        OnPropertyChanged(nameof(CanCancelSale));
        OnPropertyChanged(nameof(CanViewCurrentCashJournal));
        OnPropertyChanged(nameof(CanConfirmRemittances));
        OnPropertyChanged(nameof(CanHoldCart));
    }

    public async Task<Result<IReadOnlyList<PaymentMethodOption>>> GetPaymentMethodsAsync(
        CancellationToken cancellationToken) =>
        await _paymentMethodsHandler.ExecuteAsync(cancellationToken);

    public async Task CompleteSaleAsync(
        IReadOnlyList<SalePayment> payments,
        CancellationToken cancellationToken,
        InvoiceCustomerDetails? invoiceCustomer = null)
    {
        if (IsBusy || !HasOpenCashSession)
        {
            ErrorMessage = Strings.CashSessionRequired;
            return;
        }

        IsBusy = true;
        ErrorMessage = string.Empty;
        SuccessMessage = string.Empty;
        ReceiptPreviewText = string.Empty;
        InvoiceErrorMessage = string.Empty;
        HasInvoiceRetry = false;
        _pendingInvoiceSaleId = null;
        _pendingInvoiceCustomer = null;
        _pendingInvoicePdf = null;
        ShowPrinterSettingsAction = false;
        try
        {
            var command = new CompleteSaleCommand(
                _posCart.Lines.Select(line => new SaleCartLine(
                    line.VariantId,
                    line.Quantity,
                    line.DiscountBasisPoints,
                    line.DiscountAmountAriary)).ToArray(),
                _posCart.GlobalDiscountBasisPoints,
                _posCart.GlobalDiscountAmountAriary,
                payments);
            var result = await _completeSaleHandler.ExecuteAsync(command, cancellationToken);
            if (!result.IsSuccess)
            {
                ErrorMessage = result.Error.Message;
                return;
            }

            _posCart.ResetCart();
            CurrentSaleId = result.Value.Id;
            CurrentTicketNumber = result.Value.TicketNumber;
            _posCart.SuccessMessage = result.Value.TicketNumber;
            SuccessMessage = $"{Strings.SaleCompleted}: {result.Value.TicketNumber}";
            var printResult = await _printSaleReceiptHandler.ExecuteAsync(
                result.Value.Id,
                CreateReceiptLabels(),
                CancellationToken.None,
                isReprint: false);
            await LoadCurrentCashJournalAsync(cancellationToken);
            if (CanViewHistory)
            {
                await LoadHistoryAsync(cancellationToken);
            }

            if (!printResult.IsSuccess)
            {
                SetReceiptPrintFailure(printResult);
            }

            if (invoiceCustomer is not null)
            {
                _pendingInvoiceSaleId = result.Value.Id;
                _pendingInvoiceCustomer = invoiceCustomer;
                await GenerateAndDeliverInvoiceAsync(cancellationToken);
            }
        }
        finally
        {
            IsBusy = false;
        }
    }

    private long? _pendingInvoiceSaleId;
    private InvoiceCustomerDetails? _pendingInvoiceCustomer;
    private InvoicePdfFile? _pendingInvoicePdf;

    public async Task IssueInvoiceAsync(long saleId, InvoiceCustomerDetails customer)
    {
        if (IsBusy)
        {
            return;
        }

        _pendingInvoiceSaleId = saleId;
        _pendingInvoiceCustomer = customer;
        _pendingInvoicePdf = null;
        IsBusy = true;
        InvoiceErrorMessage = string.Empty;
        try
        {
            await GenerateAndDeliverInvoiceAsync(CancellationToken.None);
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand(CanExecute = nameof(CanRetryInvoice))]
    private async Task RetryInvoiceAsync()
    {
        if (!CanRetryInvoice)
        {
            return;
        }

        IsBusy = true;
        InvoiceErrorMessage = string.Empty;
        try
        {
            if (_pendingInvoicePdf is not null)
            {
                await DeliverInvoiceAsync(_pendingInvoicePdf, CancellationToken.None);
            }
            else
            {
                await GenerateAndDeliverInvoiceAsync(CancellationToken.None);
            }
        }
        finally
        {
            IsBusy = false;
        }
    }

    private async Task GenerateAndDeliverInvoiceAsync(CancellationToken cancellationToken)
    {
        if (_pendingInvoiceSaleId is not { } saleId || _pendingInvoiceCustomer is null)
        {
            return;
        }

        var result = await _issueInvoiceHandler.ExecuteAsync(
            saleId,
            _pendingInvoiceCustomer,
            cancellationToken);
        if (!result.IsSuccess)
        {
            InvoiceErrorMessage = result.Error.Message;
            HasInvoiceRetry = true;
            return;
        }

        await DeliverInvoiceAsync(result.Value, cancellationToken);
    }

    private async Task DeliverInvoiceAsync(InvoicePdfFile invoice, CancellationToken cancellationToken)
    {
        _pendingInvoicePdf = invoice;
        var result = await _invoiceFileDelivery.SaveAndOpenAsync(invoice, cancellationToken);
        if (!result.IsSuccess)
        {
            InvoiceErrorMessage = result.Error.Message;
            HasInvoiceRetry = true;
            return;
        }

        _pendingInvoiceSaleId = null;
        _pendingInvoiceCustomer = null;
        _pendingInvoicePdf = null;
        HasInvoiceRetry = false;
        InvoiceErrorMessage = string.Empty;
        SuccessMessage = Strings.InvoiceCreated;
    }

    [RelayCommand(CanExecute = nameof(CanStartReprintCurrentTicket))]
    private async Task ReprintCurrentTicketAsync()
    {
        if (!CanStartReprintCurrentTicket || CurrentSaleId is not { } saleId)
        {
            return;
        }

        IsBusy = true;
        ErrorMessage = string.Empty;
        ReceiptPreviewText = string.Empty;
        ShowPrinterSettingsAction = false;
        try
        {
            var result = await _printSaleReceiptHandler.ExecuteAsync(
                saleId,
                CreateReceiptLabels(),
                CancellationToken.None,
                isReprint: true);
            if (!result.IsSuccess)
            {
                SetReceiptPrintFailure(result);
            }
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    private async Task OpenCashSessionAsync()
    {
        if (IsBusy || HasOpenCashSession)
        {
            return;
        }

        IsBusy = true;
        ErrorMessage = string.Empty;
        try
        {
            var result = await _cashSessionHandler.ExecuteAsync(
                new OpenCashSessionCommand(OpeningFloatAr),
                CancellationToken.None);
            if (!result.IsSuccess)
            {
                ErrorMessage = result.Error.Message;
                return;
            }

            var session = await _cashSessionHandler.GetSessionStatusAsync(CancellationToken.None);
            if (!session.IsSuccess)
            {
                ErrorMessage = session.Error.Message;
                return;
            }

            ApplySessionStatus(session.Value);
            CashClosePreview = null;
            CountedCashAr = 0;
            FloatLeftAr = OpeningFloatAr;
            VarianceReason = string.Empty;
            SuccessMessage = Strings.CashOpenSuccess;
            await LoadCurrentCashJournalAsync(CancellationToken.None);
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand(CanExecute = nameof(CanPreviewCashClose))]
    private async Task RefreshCashClosePreviewAsync()
    {
        if (!CanPreviewCashClose)
        {
            return;
        }

        IsBusy = true;
        ErrorMessage = string.Empty;
        try
        {
            var result = await _closeCashSessionHandler.GetPreviewAsync(
                GetCashDenominationCounts(),
                FloatLeftAr,
                CancellationToken.None);
            if (!result.IsSuccess)
            {
                ErrorMessage = result.Error.Message;
                CashClosePreview = null;
                return;
            }

            CashClosePreview = result.Value;
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand(CanExecute = nameof(CanCloseCashSession))]
    private async Task CloseCashSessionAsync()
    {
        if (!CanCloseCashSession)
        {
            return;
        }

        IsBusy = true;
        ErrorMessage = string.Empty;
        SuccessMessage = string.Empty;
        try
        {
            var result = await _closeCashSessionHandler.ExecuteAsync(
                new CloseCashSessionCommand(
                    GetCashDenominationCounts(),
                    FloatLeftAr,
                    VarianceReason),
                CancellationToken.None);
            if (!result.IsSuccess)
            {
                ErrorMessage = result.Error.Message;
                return;
            }

            CashClosePreview = result.Value.Summary;
            var session = await _cashSessionHandler.GetSessionStatusAsync(CancellationToken.None);
            if (!session.IsSuccess)
            {
                ErrorMessage = session.Error.Message;
                return;
            }

            ApplySessionStatus(session.Value);
            SuccessMessage = Strings.CashCloseSuccess;
            ErrorMessage = result.Value.BackupError?.Message ?? string.Empty;
            CashRemittanceSlip = result.Value.RemittanceSlip;
            CashRemittanceSlipText = TextPreviewRenderer.Render(
                CashReportDocumentBuilder.BuildRemittanceSlip(
                    result.Value.RemittanceSlip,
                    CreateCashReportLabels(),
                    ReceiptDocumentBuilder.DefaultColumns));
            CashJournal = null;
            CashJournalSales.Clear();
            await LoadPendingCashRemittancesAsync(CancellationToken.None);
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand(CanExecute = nameof(CanPrintCashRemittanceSlip))]
    private Task PrintCashRemittanceSlipAsync() =>
        CashRemittanceSlip is { } slip
            ? PrintCashReportAsync(cancellationToken =>
                _printCashReportHandler.PrintRemittanceSlipAsync(
                    slip,
                    CreateCashReportLabels(),
                    cancellationToken))
            : Task.CompletedTask;

    [RelayCommand(CanExecute = nameof(CanPrintCashDailySummary))]
    private Task PrintCashDailySummaryAsync() =>
        CashJournal is { } summary
            ? PrintCashReportAsync(cancellationToken =>
                _printCashReportHandler.PrintDailySummaryAsync(
                    summary,
                    _businessClock.Today,
                    CreateCashReportLabels(),
                    cancellationToken))
            : Task.CompletedTask;

    [RelayCommand(CanExecute = nameof(CanRecordCashMovement))]
    private Task RecordCashExpenseAsync() => RecordCashMovementAsync(CashMovementType.Expense);

    [RelayCommand(CanExecute = nameof(CanRecordCashMovement))]
    private Task RecordCashWithdrawalAsync() => RecordCashMovementAsync(CashMovementType.Withdrawal);

    [RelayCommand(CanExecute = nameof(CanRecordCashMovement))]
    private Task RecordCashDepositAsync() => RecordCashMovementAsync(CashMovementType.Deposit);

    [RelayCommand(CanExecute = nameof(CanHoldCart))]
    private void HoldCurrentCart()
    {
        if (!CanHoldCart)
        {
            return;
        }

        var lines = _posCart.Lines.Select(line => new HeldCartLine(
            line.VariantId,
            line.Quantity,
            line.DiscountBasisPoints,
            line.DiscountAmountAriary,
            line.ProductName,
            line.VariantName,
            line.RetailUnitPriceAriary,
            line.WholesaleUnitPriceAriary,
            line.QuantityOnHand)
        {
            ProductId = line.ProductId
        }).ToArray();
        var result = _holdCartHandler.Execute(new HoldCartCommand(
            lines,
            _posCart.GlobalDiscountBasisPoints,
            _posCart.GlobalDiscountAmountAriary));
        if (!result.IsSuccess)
        {
            ErrorMessage = result.Error.Message;
            return;
        }

        HeldCarts.Add(result.Value);
        _posCart.ResetCart();
        OnPropertyChanged(nameof(CanHoldCart));
    }

    [RelayCommand]
    private async Task ResumeHeldCartAsync(HeldCart? heldCart)
    {
        if (heldCart is null || IsBusy)
        {
            return;
        }

        var result = await _resumeHeldCartHandler.ExecuteAsync(
            heldCart.Id,
            CancellationToken.None);
        if (!result.IsSuccess)
        {
            ErrorMessage = result.Error.Message;
            return;
        }

        _posCart.LoadHeldCart(result.Value);
        HeldCarts.Remove(heldCart);
        ErrorMessage = string.Empty;
        OnPropertyChanged(nameof(CanHoldCart));
    }

    [RelayCommand]
    private async Task LoadHistoryAsync(CancellationToken cancellationToken)
    {
        if (!CanViewHistory)
        {
            return;
        }

        SalesHistoryPageIndex = 0;
        await LoadSalesHistoryPageAsync(cancellationToken);
    }

    [RelayCommand(CanExecute = nameof(CanGoToPreviousSalesHistoryPage))]
    private async Task PreviousSalesHistoryPageAsync()
    {
        if (!CanGoToPreviousSalesHistoryPage)
        {
            return;
        }

        SalesHistoryPageIndex--;
        await LoadSalesHistoryPageAsync(CancellationToken.None);
    }

    [RelayCommand(CanExecute = nameof(CanGoToNextSalesHistoryPage))]
    private async Task NextSalesHistoryPageAsync()
    {
        if (!CanGoToNextSalesHistoryPage)
        {
            return;
        }

        SalesHistoryPageIndex++;
        await LoadSalesHistoryPageAsync(CancellationToken.None);
    }

    private async Task LoadSalesHistoryPageAsync(CancellationToken cancellationToken)
    {
        DateOnly? from = FromDate is { } start ? DateOnly.FromDateTime(start) : null;
        DateOnly? to = ToDate is { } end ? DateOnly.FromDateTime(end) : null;
        var query = new SalesHistoryQuery(
            string.IsNullOrWhiteSpace(TicketFilter) ? null : TicketFilter.Trim(),
            from,
            to,
            SelectedSeller?.Id,
            SalesHistoryPageIndex,
            SalesHistoryPageSize);
        var result = await _salesHistoryHandler.ListAsync(query, cancellationToken);
        if (!result.IsSuccess)
        {
            ErrorMessage = result.Error.Message;
            return;
        }

        Sales.Clear();
        foreach (var sale in result.Value.Items)
        {
            Sales.Add(sale);
        }

        SalesHistoryTotalCount = result.Value.TotalCount;
        SelectedSale = Sales.FirstOrDefault();
        ErrorMessage = string.Empty;
        NotifySalesHistoryStateChanged();
    }

    [RelayCommand]
    private async Task ClearHistoryFiltersAsync()
    {
        TicketFilter = string.Empty;
        FromDate = null;
        ToDate = null;
        SelectedSeller = null;
        await LoadHistoryAsync(CancellationToken.None);
    }

    [RelayCommand]
    private async Task LoadSelectedSaleDetailAsync(CancellationToken cancellationToken)
    {
        if (SelectedSale is null)
        {
            return;
        }

        var result = await _salesHistoryHandler.GetDetailAsync(SelectedSale.Id, cancellationToken);
        if (!result.IsSuccess)
        {
            ErrorMessage = result.Error.Message;
            return;
        }

        SelectedSaleLines.Clear();
        foreach (var line in result.Value.Lines)
        {
            SelectedSaleLines.Add(line);
        }

        SelectedSalePayments.Clear();
        foreach (var payment in result.Value.Payments)
        {
            SelectedSalePayments.Add(payment);
        }
    }

    [RelayCommand]
    private async Task CancelSelectedSaleAsync()
    {
        if (!CanCancelSale || SelectedSale is null || IsBusy)
        {
            return;
        }

        IsBusy = true;
        ErrorMessage = string.Empty;
        try
        {
            var result = await _cancelSaleHandler.ExecuteAsync(
                new SaleCancellationCommand(
                    SelectedSale.Id,
                    CancellationReason,
                    RefundPaymentMethodId),
                CancellationToken.None);
            if (!result.IsSuccess)
            {
                ErrorMessage = result.Error.Message;
                return;
            }

            CancellationReason = string.Empty;
            SuccessMessage = Strings.SaleCancelled;
            await LoadCurrentCashJournalAsync(CancellationToken.None);
            await LoadHistoryAsync(CancellationToken.None);
        }
        finally
        {
            IsBusy = false;
        }
    }

    private bool CanConfirmCashRemittance(PendingCashRemittance? remittance) =>
        CanConfirmRemittances && !IsBusy && remittance is not null;

    [RelayCommand(CanExecute = nameof(CanConfirmCashRemittance))]
    private async Task ConfirmCashRemittanceAsync(PendingCashRemittance remittance)
    {
        if (!CanConfirmRemittances || IsBusy)
        {
            return;
        }

        IsBusy = true;
        ErrorMessage = string.Empty;
        SuccessMessage = string.Empty;
        try
        {
            var result = await _cashRemittanceHandler.ConfirmReceivedAsync(
                remittance.RemittanceId,
                CancellationToken.None);
            if (!result.IsSuccess)
            {
                ErrorMessage = result.Error.Message;
                return;
            }

            SuccessMessage = Strings.CashRemittanceConfirmSuccess;
            await LoadPendingCashRemittancesAsync(CancellationToken.None);
        }
        finally
        {
            IsBusy = false;
        }
    }

    public void ClearSessionData()
    {
        _heldCartStore.Clear();
        HeldCarts.Clear();
        PaymentMethods.Clear();
        CashJournalSales.Clear();
        CashJournal = null;
        PendingCashRemittances.Clear();
        CashRemittanceSlip = null;
        CashRemittanceSlipText = string.Empty;
        Sellers.Clear();
        Sales.Clear();
        SalesHistoryPageIndex = 0;
        SalesHistoryTotalCount = 0;
        SelectedSaleLines.Clear();
        SelectedSalePayments.Clear();
        CurrentSaleId = null;
        CurrentTicketNumber = string.Empty;
        HasOpenCashSession = false;
        RequiresPreviousSessionClosure = false;
        CashSessionOpenedAtUtc = null;
        CashSessionOpeningFloatAr = 0;
        CashSessionBusinessDate = null;
        CashClosePreview = null;
        ResetCashDenominationCounts();
        FloatLeftAr = 0;
        CashMovementAmountAr = 0;
        CashMovementReason = string.Empty;
        VarianceReason = string.Empty;
        ErrorMessage = string.Empty;
        SuccessMessage = string.Empty;
        ReceiptPreviewText = string.Empty;
        ShowPrinterSettingsAction = false;
    }

    partial void OnIsBusyChanged(bool value)
    {
        OnPropertyChanged(nameof(CanHoldCart));
        OnPropertyChanged(nameof(CanPrintCashRemittanceSlip));
        OnPropertyChanged(nameof(CanPrintCashDailySummary));
        OnPropertyChanged(nameof(CanReprintCurrentTicket));
        OnPropertyChanged(nameof(CanStartReprintCurrentTicket));
        OnPropertyChanged(nameof(CanCheckout));
        OnPropertyChanged(nameof(CanOpenCashSession));
        OnPropertyChanged(nameof(CanPreviewCashClose));
        OnPropertyChanged(nameof(CanCloseCashSession));
        OnPropertyChanged(nameof(CanRecordCashMovement));
        HoldCurrentCartCommand.NotifyCanExecuteChanged();
        ReprintCurrentTicketCommand.NotifyCanExecuteChanged();
        RetryInvoiceCommand.NotifyCanExecuteChanged();
        OnPropertyChanged(nameof(CanRetryInvoice));
        RefreshCashClosePreviewCommand.NotifyCanExecuteChanged();
        CloseCashSessionCommand.NotifyCanExecuteChanged();
        NotifyCashMovementCommands();
        ConfirmCashRemittanceCommand.NotifyCanExecuteChanged();
        PrintCashRemittanceSlipCommand.NotifyCanExecuteChanged();
        PrintCashDailySummaryCommand.NotifyCanExecuteChanged();
        NotifySalesHistoryStateChanged();
    }

    private void NotifySalesHistoryStateChanged()
    {
        OnPropertyChanged(nameof(SalesHistoryPageCount));
        OnPropertyChanged(nameof(SalesHistoryPageDescription));
        OnPropertyChanged(nameof(CanGoToPreviousSalesHistoryPage));
        OnPropertyChanged(nameof(CanGoToNextSalesHistoryPage));
        PreviousSalesHistoryPageCommand.NotifyCanExecuteChanged();
        NextSalesHistoryPageCommand.NotifyCanExecuteChanged();
    }

    partial void OnSalesHistoryPageIndexChanged(int value) =>
        NotifySalesHistoryStateChanged();

    partial void OnSalesHistoryTotalCountChanged(int value) =>
        NotifySalesHistoryStateChanged();

    partial void OnReceiptPreviewTextChanged(string value) =>
        OnPropertyChanged(nameof(HasReceiptPreview));

    partial void OnHasInvoiceRetryChanged(bool value)
    {
        OnPropertyChanged(nameof(CanRetryInvoice));
        RetryInvoiceCommand.NotifyCanExecuteChanged();
    }

    partial void OnShowPrinterSettingsActionChanged(bool value) =>
        OnPropertyChanged(nameof(CanOpenPrinterSettings));

    partial void OnHasOpenCashSessionChanged(bool value)
    {
        OnPropertyChanged(nameof(CanCheckout));
        OnCashSessionAvailabilityChanged();
    }

    partial void OnRequiresPreviousSessionClosureChanged(bool value)
    {
        OnPropertyChanged(nameof(PreviousSessionWarningText));
        OnCashSessionAvailabilityChanged();
    }

    partial void OnCashSessionBusinessDateChanged(DateOnly? value) =>
        OnPropertyChanged(nameof(PreviousSessionWarningText));

    partial void OnCashClosePreviewChanged(CashDueSummary? value)
    {
        OnPropertyChanged(nameof(HasCashClosePreview));
        OnPropertyChanged(nameof(CanCloseCashSession));
        CloseCashSessionCommand.NotifyCanExecuteChanged();
    }

    partial void OnCashJournalChanged(CashJournalSummary? value)
    {
        OnPropertyChanged(nameof(HasCashJournal));
        OnPropertyChanged(nameof(NoCashJournal));
        OnPropertyChanged(nameof(HasCancelledCashSales));
        OnPropertyChanged(nameof(CanPrintCashDailySummary));
        PrintCashDailySummaryCommand.NotifyCanExecuteChanged();
    }

    partial void OnCashRemittanceSlipTextChanged(string value) =>
        OnPropertyChanged(nameof(HasCashRemittanceSlip));

    partial void OnCashRemittanceSlipChanged(CashRemittanceSlip? value)
    {
        OnPropertyChanged(nameof(CanPrintCashRemittanceSlip));
        PrintCashRemittanceSlipCommand.NotifyCanExecuteChanged();
    }

    partial void OnFloatLeftArChanged(long value) => InvalidateCashClosePreview();

    partial void OnCashMovementAmountArChanged(long value) => NotifyCashMovementCommands();

    partial void OnCashMovementReasonChanged(string value) => NotifyCashMovementCommands();

    partial void OnTicketFilterChanged(string value) =>
        LoadHistoryCommand.NotifyCanExecuteChanged();

    partial void OnFromDateChanged(DateTime? value) =>
        LoadHistoryCommand.NotifyCanExecuteChanged();

    partial void OnToDateChanged(DateTime? value) =>
        LoadHistoryCommand.NotifyCanExecuteChanged();

    private void OnCartLinesChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        OnPropertyChanged(nameof(CanHoldCart));
        OnPropertyChanged(nameof(CanCheckout));
        HoldCurrentCartCommand.NotifyCanExecuteChanged();
    }

    private void OnCashSessionAvailabilityChanged()
    {
        OnPropertyChanged(nameof(CanOpenCashSession));
        OnPropertyChanged(nameof(CanPreviewCashClose));
        OnPropertyChanged(nameof(CanCloseCashSession));
        OnPropertyChanged(nameof(HasClosableCashSession));
        OnPropertyChanged(nameof(CanRecordCashMovement));
        RefreshCashClosePreviewCommand.NotifyCanExecuteChanged();
        CloseCashSessionCommand.NotifyCanExecuteChanged();
        NotifyCashMovementCommands();
    }

    private void ApplySessionStatus(CashSessionStatus status)
    {
        HasOpenCashSession = status.IsOpenForBusinessDate;
        RequiresPreviousSessionClosure = status.RequiresPreviousSessionClosure;
        CashSessionOpenedAtUtc = status.OpenedAtUtc;
        CashSessionOpeningFloatAr = status.OpeningFloatAr ?? 0;
        CashSessionBusinessDate = status.OpenSessionBusinessDate;
    }

    partial void OnCurrentSaleIdChanged(long? value) =>
        NotifyReprintCapabilitiesChanged();

    private void NotifyReprintCapabilitiesChanged()
    {
        OnPropertyChanged(nameof(CanReprintCurrentTicket));
        OnPropertyChanged(nameof(CanStartReprintCurrentTicket));
        ReprintCurrentTicketCommand.NotifyCanExecuteChanged();
    }

    private void SetReceiptPrintFailure(ReceiptPrintOutcome outcome)
    {
        ErrorMessage = outcome.Error.Code == "Printer.Unavailable"
            ? $"{Strings.ReceiptPrintFailed}: {Strings.PrinterNotConfiguredMessage}"
            : $"{Strings.ReceiptPrintFailed}: {outcome.Error.Message}";
        ReceiptPreviewText = outcome.TextPreview ?? string.Empty;
        ShowPrinterSettingsAction = outcome.Error.Code == "Printer.Unavailable";
    }

    private static ReceiptLabels CreateReceiptLabels() =>
        new(
            Strings.ReceiptTelephone,
            Strings.ReceiptNif,
            Strings.ReceiptStat,
            Strings.ReceiptTicket,
            Strings.ReceiptSeller,
            Strings.ReceiptSubtotal,
            Strings.ReceiptDiscount,
            Strings.ReceiptTotal,
            Strings.ReceiptChange,
            Strings.ReceiptReference);

    private static CashReportLabels CreateCashReportLabels() =>
        new(
            Strings.CashRemittanceSlipTitle,
            Strings.CashDailySummaryTitle,
            Strings.CashSlipDate,
            Strings.CashSlipSession,
            Strings.CashSlipSeller,
            Strings.CashSlipOpeningFloat,
            Strings.CashSlipExpected,
            Strings.CashSlipCounted,
            Strings.CashSlipVariance,
            Strings.CashSlipVarianceReason,
            Strings.CashSlipFloatLeft,
            Strings.CashSlipRemittance,
            Strings.CashSlipTickets,
            Strings.CashSlipNoTickets,
            Strings.CashSlipSellerSignature,
            Strings.CashSlipOwnerSignature,
            Strings.CashJournalCompletedCount,
            Strings.CashJournalCancelledCount,
            Strings.CashJournalSalesTotal,
            Strings.CashJournalCashSales,
            Strings.CashJournalMovements,
            Strings.CashJournalOtherPayments,
            Strings.CashJournalCancelledCash);

    private async Task PrintCashReportAsync(
        Func<CancellationToken, Task<ReceiptPrintOutcome>> print)
    {
        if (IsBusy)
        {
            return;
        }

        IsBusy = true;
        ErrorMessage = string.Empty;
        SuccessMessage = string.Empty;
        ReceiptPreviewText = string.Empty;
        ShowPrinterSettingsAction = false;
        try
        {
            var outcome = await print(CancellationToken.None);
            if (!outcome.IsSuccess)
            {
                ErrorMessage = outcome.Error.Code == "Printer.Unavailable"
                    ? $"{Strings.CashReportPrintFailed}: {Strings.PrinterNotConfiguredMessage}"
                    : $"{Strings.CashReportPrintFailed}: {outcome.Error.Message}";
                ReceiptPreviewText = outcome.TextPreview ?? string.Empty;
                ShowPrinterSettingsAction = outcome.Error.Code == "Printer.Unavailable";
                return;
            }

            SuccessMessage = Strings.CashReportPrintSuccess;
        }
        finally
        {
            IsBusy = false;
        }
    }

    private void InvalidateCashClosePreview()
    {
        CashClosePreview = null;
        OnPropertyChanged(nameof(CanCloseCashSession));
        CloseCashSessionCommand.NotifyCanExecuteChanged();
    }

    private CashDenominationCount[] GetCashDenominationCounts() =>
        CashDenominationCounts.Select(item =>
            new CashDenominationCount(item.DenominationAr, item.Count)).ToArray();

    private void ResetCashDenominationCounts()
    {
        foreach (var item in CashDenominationCounts)
        {
            item.Count = 0;
        }

        RecalculateCountedCash();
    }

    private void RecalculateCountedCash()
    {
        try
        {
            CountedCashAr = CashDenominationCalculator.CalculateTotal(GetCashDenominationCounts());
            IsCashDenominationCountValid = true;
        }
        catch (ArgumentException)
        {
            IsCashDenominationCountValid = false;
        }

        OnPropertyChanged(nameof(CountedCashAr));
        OnPropertyChanged(nameof(IsCashDenominationCountValid));
        OnPropertyChanged(nameof(HasInvalidCashDenominationCount));
        InvalidateCashClosePreview();
    }

    private async Task RecordCashMovementAsync(CashMovementType type)
    {
        if (!CanRecordCashMovement)
        {
            return;
        }

        IsBusy = true;
        ErrorMessage = string.Empty;
        SuccessMessage = string.Empty;
        try
        {
            var result = await _cashMovementHandler.ExecuteAsync(
                new RecordCashMovementCommand(type, CashMovementAmountAr, CashMovementReason),
                CancellationToken.None);
            if (!result.IsSuccess)
            {
                ErrorMessage = result.Error.Message;
                return;
            }

            CashMovementAmountAr = 0;
            CashMovementReason = string.Empty;
            InvalidateCashClosePreview();
            SuccessMessage = Strings.CashMovementSuccess;
            await LoadCurrentCashJournalAsync(CancellationToken.None);
        }
        finally
        {
            IsBusy = false;
        }
    }

    private void NotifyCashMovementCommands()
    {
        OnPropertyChanged(nameof(CanRecordCashMovement));
        RecordCashExpenseCommand.NotifyCanExecuteChanged();
        RecordCashWithdrawalCommand.NotifyCanExecuteChanged();
        RecordCashDepositCommand.NotifyCanExecuteChanged();
    }

    private async Task LoadPendingCashRemittancesAsync(CancellationToken cancellationToken)
    {
        PendingCashRemittances.Clear();
        if (!CanConfirmRemittances)
        {
            return;
        }

        var result = await _cashRemittanceHandler.GetPendingAsync(cancellationToken);
        if (!result.IsSuccess)
        {
            ErrorMessage = result.Error.Message;
            return;
        }

        foreach (var remittance in result.Value)
        {
            PendingCashRemittances.Add(remittance);
        }
    }

    public sealed partial class CashDenominationCountViewModel(long denominationAr) : ObservableObject
    {
        [ObservableProperty]
        private int _count;

        public long DenominationAr { get; } = denominationAr;
    }

    private async Task LoadCurrentCashJournalAsync(CancellationToken cancellationToken)
    {
        if (!CanViewCurrentCashJournal)
        {
            CashJournal = null;
            CashJournalSales.Clear();
            return;
        }

        var result = await _cashJournalHandler.GetCurrentAsync(cancellationToken);
        if (!result.IsSuccess)
        {
            ErrorMessage = result.Error.Message;
            return;
        }

        CashJournal = result.Value;
        CashJournalSales.Clear();
        if (CashJournal is not null)
        {
            foreach (var sale in CashJournal.Sales)
            {
                CashJournalSales.Add(sale);
            }
        }
    }
}
