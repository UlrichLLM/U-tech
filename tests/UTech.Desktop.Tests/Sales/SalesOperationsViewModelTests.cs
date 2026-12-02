using UTech.Application.Abstractions;
using UTech.Application.Authorization;
using UTech.Application.Features.Cash;
using UTech.Application.Features.Catalog;
using UTech.Application.Features.Identity;
using UTech.Application.Features.Invoices;
using UTech.Application.Features.Printing;
using UTech.Application.Features.Sales;
using UTech.Desktop.Features.Catalog;
using UTech.Desktop.Features.Sales;
using UTech.Desktop.Resources;
using UTech.Desktop.Shell;
using UTech.Domain.Cash;
using UTech.Domain.Common;
using UTech.Domain.Identity;

namespace UTech.Desktop.Tests.Sales;

public sealed class SalesOperationsViewModelTests
{
    [Fact]
    public async Task CompleteSale_PrintsOnlyAfterSaleStoreCompletesAndKeepsTicketReprintable()
    {
        var user = new TestCurrentUser(Role.Owner);
        var authorization = new AuthorizationService(user);
        var salesStore = new MemorySalesStore
        {
            CheckoutSnapshot = new CheckoutSnapshot(
                7,
                new DateOnly(2026, 11, 5),
                false,
                [new SaleVariantSnapshot(
                    1,
                    true,
                    true,
                    "SKU-1",
                    "Produit · Noir · M",
                    "Produit",
                    "Noir · M",
                    2,
                    25_000,
                    20_000,
                    null,
                    null)],
                [new SalePaymentMethodSnapshot(1, true, false, true)])
        };
        var receiptStore = new MemoryReceiptStore(() => salesStore.CompletedSaleCount)
        {
            PrinterSettings = new PrinterSettings(null, 42, 19, 858)
        };
        var receiptPrinter = new MemoryReceiptPrinter();
        var cart = CreateCart(user, authorization);
        cart.LoadHeldCart(new HeldCart(
            Guid.NewGuid(),
            [new HeldCartLine(1, 1, 0, 0, "Produit", "Noir · M", 25_000, 20_000, 2)],
            0,
            0,
            new DateTime(2026, 11, 5, 8, 0, 0, DateTimeKind.Utc)));
        var viewModel = CreateViewModel(
            user,
            authorization,
            salesStore,
            new MemoryCashSessionStore(),
            new HeldCartStore(),
            cart,
            receiptStore: receiptStore,
            receiptPrinter: receiptPrinter);

        await viewModel.InitializeAsync(TestContext.Current.CancellationToken);
        await viewModel.OpenCashSessionCommand.ExecuteAsync(null);
        await viewModel.CompleteSaleAsync(
            [new SalePayment(1, 25_000, 25_000, null)],
            TestContext.Current.CancellationToken);

        Assert.Equal(1, receiptStore.ReadCount);
        Assert.Equal(1, receiptStore.CompletedSaleCountAtRead);
        Assert.Equal(1, receiptStore.LastSaleId);
        Assert.Equal("T-2026-000001", viewModel.CurrentTicketNumber);
        Assert.True(viewModel.CanReprintCurrentTicket);
        Assert.Contains(Strings.PrinterNotConfiguredMessage, viewModel.ErrorMessage, StringComparison.Ordinal);
        Assert.True(viewModel.CanOpenPrinterSettings);
        Assert.True(viewModel.HasReceiptPreview);
        Assert.Contains("T-2026-000001", viewModel.ReceiptPreviewText, StringComparison.Ordinal);
        Assert.Contains("Vente enregistrée", viewModel.SuccessMessage, StringComparison.Ordinal);
        Assert.Empty(cart.Lines);

        receiptStore.PrinterSettings = new PrinterSettings("Thermal-80", 42, 19, 858);
        await viewModel.ReprintCurrentTicketCommand.ExecuteAsync(null);

        Assert.Equal(2, receiptStore.ReadCount);
        Assert.Equal(1, receiptPrinter.PrintCount);
        Assert.Equal(1, receiptStore.ReprintCount);

        salesStore.SaveOutcome = CompleteSaleSaveOutcome.CashSessionClosed;
        cart.LoadHeldCart(new HeldCart(
            Guid.NewGuid(),
            [new HeldCartLine(1, 1, 0, 0, "Produit", "Noir · M", 25_000, 20_000, 2)],
            0,
            0,
            new DateTime(2026, 11, 5, 8, 0, 0, DateTimeKind.Utc)));
        await viewModel.CompleteSaleAsync(
            [new SalePayment(1, 25_000, 25_000, null)],
            TestContext.Current.CancellationToken);

        Assert.Equal(2, receiptStore.ReadCount);
        Assert.Equal(1, receiptPrinter.PrintCount);
    }

    [Fact]
    public async Task CompleteSale_DisablesCheckoutAndReprintWhilePrinterIsBusy()
    {
        var user = new TestCurrentUser(Role.Seller);
        var authorization = new AuthorizationService(user);
        var salesStore = new MemorySalesStore
        {
            CheckoutSnapshot = new CheckoutSnapshot(
                7,
                new DateOnly(2026, 11, 5),
                false,
                [new SaleVariantSnapshot(
                    1,
                    true,
                    true,
                    "SKU-1",
                    "Produit · Noir · M",
                    "Produit",
                    "Noir · M",
                    2,
                    25_000,
                    20_000,
                    null,
                    null)],
                [new SalePaymentMethodSnapshot(1, true, false, true)])
        };
        var receiptPrinter = new MemoryReceiptPrinter
        {
            PrintCompletion = new TaskCompletionSource<Result>(
                TaskCreationOptions.RunContinuationsAsynchronously)
        };
        var cart = CreateCart(user, authorization);
        cart.LoadHeldCart(new HeldCart(
            Guid.NewGuid(),
            [new HeldCartLine(1, 1, 0, 0, "Produit", "Noir · M", 25_000, 20_000, 2)],
            0,
            0,
            new DateTime(2026, 11, 5, 8, 0, 0, DateTimeKind.Utc)));
        var viewModel = CreateViewModel(
            user,
            authorization,
            salesStore,
            new MemoryCashSessionStore(),
            new HeldCartStore(),
            cart,
            receiptPrinter: receiptPrinter);

        await viewModel.InitializeAsync(TestContext.Current.CancellationToken);
        await viewModel.OpenCashSessionCommand.ExecuteAsync(null);
        var saleTask = viewModel.CompleteSaleAsync(
            [new SalePayment(1, 25_000, 25_000, null)],
            TestContext.Current.CancellationToken);

        Assert.True(viewModel.IsBusy);
        Assert.False(viewModel.CanCheckout);
        Assert.True(viewModel.CanReprintCurrentTicket);
        Assert.False(viewModel.ReprintCurrentTicketCommand.CanExecute(null));

        receiptPrinter.PrintCompletion.SetResult(Result.Success());
        await saleTask;
    }

    [Fact]
    public async Task IssueInvoice_DisablesCheckoutWhilePdfDeliveryIsPending()
    {
        var user = new TestCurrentUser(Role.Seller);
        var authorization = new AuthorizationService(user);
        var salesStore = new MemorySalesStore();
        var cart = CreateCart(user, authorization);
        cart.LoadHeldCart(new HeldCart(
            Guid.NewGuid(),
            [new HeldCartLine(1, 1, 0, 0, "Produit", "Noir · M", 25_000, 20_000, 2)],
            0,
            0,
            new DateTime(2026, 11, 5, 8, 0, 0, DateTimeKind.Utc)));
        var delivery = new MemoryInvoiceFileDelivery
        {
            DeliveryCompletion = new TaskCompletionSource<Result>(
                TaskCreationOptions.RunContinuationsAsynchronously)
        };
        var viewModel = CreateViewModel(
            user,
            authorization,
            salesStore,
            new MemoryCashSessionStore(),
            new HeldCartStore(),
            cart,
            invoiceFileDelivery: delivery);
        await viewModel.InitializeAsync(TestContext.Current.CancellationToken);
        await viewModel.OpenCashSessionCommand.ExecuteAsync(null);

        var issueTask = viewModel.IssueInvoiceAsync(
            17,
            new InvoiceCustomerDetails("Client", null, null));

        Assert.True(viewModel.IsBusy);
        Assert.False(viewModel.CanCheckout);
        Assert.False(viewModel.CanRetryInvoice);
        delivery.DeliveryCompletion.SetResult(Result.Success());
        await issueTask;
        Assert.False(viewModel.IsBusy);
        Assert.False(viewModel.HasInvoiceRetry);
    }

    [Fact]
    public async Task IssueInvoice_OutputFailureExposesRetryAndReusesGeneratedPdf()
    {
        var user = new TestCurrentUser(Role.Seller);
        var authorization = new AuthorizationService(user);
        var delivery = new MemoryInvoiceFileDelivery
        {
            Results =
            [
                Result.Failure(new Error("Invoice.Output.Failed", "Réessayez.")),
                Result.Success()
            ]
        };
        var viewModel = CreateViewModel(
            user,
            authorization,
            new MemorySalesStore(),
            new MemoryCashSessionStore(),
            new HeldCartStore(),
            CreateCart(user, authorization),
            invoiceFileDelivery: delivery);

        await viewModel.IssueInvoiceAsync(
            17,
            new InvoiceCustomerDetails("Client", null, null));
        Assert.True(viewModel.HasInvoiceRetry);
        Assert.True(viewModel.CanRetryInvoice);

        await viewModel.RetryInvoiceCommand.ExecuteAsync(null);

        Assert.Equal(2, delivery.DeliveryCount);
        Assert.False(viewModel.HasInvoiceRetry);
        Assert.Equal("La facture est prête.", viewModel.SuccessMessage);
    }

    [Fact]
    public async Task History_PaginatesWith25ItemsPerPage()
    {
        var user = new TestCurrentUser(Role.Owner);
        var authorization = new AuthorizationService(user);
        var store = new MemorySalesStore();
        for (var index = 1; index <= 30; index++)
        {
            store.HistoryItems.Add(new SaleHistoryItem(
                index,
                $"T-2026-{index:000000}",
                new DateOnly(2026, 11, 1),
                new DateTime(2026, 11, 1, 8, 0, 0, DateTimeKind.Utc),
                "PAPA Ulrich",
                15_000,
                "Completed"));
        }

        var viewModel = CreateViewModel(
            user,
            authorization,
            store,
            new MemoryCashSessionStore(),
            new HeldCartStore(),
            CreateCart(user, authorization));

        await viewModel.LoadHistoryCommand.ExecuteAsync(null);

        Assert.Equal(25, viewModel.Sales.Count);
        Assert.Equal(2, viewModel.SalesHistoryPageCount);
        Assert.Equal(30, viewModel.SalesHistoryTotalCount);
        Assert.False(viewModel.CanGoToPreviousSalesHistoryPage);
        Assert.True(viewModel.CanGoToNextSalesHistoryPage);

        await viewModel.NextSalesHistoryPageCommand.ExecuteAsync(null);

        Assert.Equal(5, viewModel.Sales.Count);
        Assert.True(viewModel.CanGoToPreviousSalesHistoryPage);
        Assert.False(viewModel.CanGoToNextSalesHistoryPage);

        await viewModel.PreviousSalesHistoryPageCommand.ExecuteAsync(null);

        Assert.Equal(25, viewModel.Sales.Count);
        Assert.Equal(1, viewModel.SalesHistoryPageIndex + 1);
    }

    [Fact]
    public async Task InitializeSeller_ShowsCashStateAndDoesNotExposeOwnerHistory()
    {
        var user = new TestCurrentUser(Role.Seller);
        var authorization = new AuthorizationService(user);
        var salesStore = new MemorySalesStore();
        var cashStore = new MemoryCashSessionStore();
        var heldCarts = new HeldCartStore();
        var cart = CreateCart(user, authorization);
        var viewModel = CreateViewModel(
            user, authorization, salesStore, cashStore, heldCarts, cart);

        await viewModel.InitializeAsync(TestContext.Current.CancellationToken);

        Assert.False(viewModel.HasOpenCashSession);
        Assert.True(viewModel.CanOpenCashSession);
        Assert.False(viewModel.CanCheckout);
        Assert.False(viewModel.CanViewHistory);
        Assert.False(viewModel.CanCancelSale);
        Assert.Single(viewModel.PaymentMethods);
        Assert.Equal(0, salesStore.HistoryReadCount);
        Assert.True(viewModel.NoHeldCarts);
        Assert.True(viewModel.NoSales);
    }

    [Fact]
    public async Task OpenCashSession_SetsStateAndClearSessionRemovesHeldCartData()
    {
        var user = new TestCurrentUser(Role.Seller);
        var authorization = new AuthorizationService(user);
        var salesStore = new MemorySalesStore();
        var cashStore = new MemoryCashSessionStore();
        var heldCarts = new HeldCartStore();
        var cart = CreateCart(user, authorization);
        var viewModel = CreateViewModel(
            user, authorization, salesStore, cashStore, heldCarts, cart);

        await viewModel.InitializeAsync(TestContext.Current.CancellationToken);
        await viewModel.OpenCashSessionCommand.ExecuteAsync(null);

        Assert.True(viewModel.HasOpenCashSession);
        Assert.False(viewModel.CanOpenCashSession);
        Assert.Equal(0, cashStore.LastOpeningFloat);
        Assert.Equal("La session de caisse est ouverte.", viewModel.SuccessMessage);

        heldCarts.Hold(new HeldCart(
            Guid.NewGuid(),
            [new HeldCartLine(1, 1, 0, 0)],
            0,
            0,
            new DateTime(2026, 11, 5, 8, 0, 0, DateTimeKind.Utc)));
        viewModel.ClearSessionData();

        Assert.False(viewModel.HasOpenCashSession);
        Assert.Empty(viewModel.HeldCarts);
        Assert.Empty(heldCarts.List());
        Assert.Empty(viewModel.PaymentMethods);
    }

    [Fact]
    public async Task RecordCashExpense_UpdatesJournalAndClearsMovementInputs()
    {
        var user = new TestCurrentUser(Role.Seller);
        var authorization = new AuthorizationService(user);
        var cashStore = new MemoryCashSessionStore();
        var viewModel = CreateViewModel(
            user,
            authorization,
            new MemorySalesStore(),
            cashStore,
            new HeldCartStore(),
            CreateCart(user, authorization));
        await viewModel.InitializeAsync(TestContext.Current.CancellationToken);
        await viewModel.OpenCashSessionCommand.ExecuteAsync(null);
        viewModel.CashMovementAmountAr = 3_000;
        viewModel.CashMovementReason = "Transport";

        await viewModel.RecordCashExpenseCommand.ExecuteAsync(null);

        Assert.Equal(CashMovementType.Expense, cashStore.LastMovementType);
        Assert.Equal(3_000, cashStore.LastMovementAmountAr);
        Assert.Equal("Transport", cashStore.LastMovementReason);
        Assert.Equal(0, viewModel.CashMovementAmountAr);
        Assert.Empty(viewModel.CashMovementReason);
        Assert.Equal("Le mouvement de caisse est enregistré.", viewModel.SuccessMessage);
    }

    [Fact]
    public async Task InitializePreviousDaySession_ShowsAlertAndBlocksOpeningAndCheckout()
    {
        var user = new TestCurrentUser(Role.Seller);
        var authorization = new AuthorizationService(user);
        var salesStore = new MemorySalesStore();
        var cashStore = new MemoryCashSessionStore
        {
            RequiresPreviousSessionClosure = true,
            OpenSessionBusinessDate = new DateOnly(2026, 11, 6)
        };
        var viewModel = CreateViewModel(
            user,
            authorization,
            salesStore,
            cashStore,
            new HeldCartStore(),
            CreateCart(user, authorization),
            businessDate: new DateOnly(2026, 11, 7));

        await viewModel.InitializeAsync(TestContext.Current.CancellationToken);

        Assert.True(viewModel.RequiresPreviousSessionClosure);
        Assert.False(viewModel.HasOpenCashSession);
        Assert.Equal("La caisse du 06/11 n'a pas été clôturée.", viewModel.PreviousSessionWarningText);
        Assert.False(viewModel.CanOpenCashSession);
        Assert.False(viewModel.CanCheckout);
        var userSession = new UserSession();
        userSession.SignIn(new AuthenticatedUser(42, "seller", "Vendeur", Role.Seller, false));
        var shell = new ShellViewModel(new NavigationService(authorization, user), userSession, viewModel);
        Assert.Equal("Caisse ouverte · session du 06/11 à clôturer", shell.CashStatusText);
    }

    [Fact]
    public async Task InitializeSellerLoadsCurrentCashJournalWithoutOwnerHistory()
    {
        var user = new TestCurrentUser(Role.Seller);
        var authorization = new AuthorizationService(user);
        var salesStore = new MemorySalesStore();
        var cashStore = new MemoryCashSessionStore
        {
            IsOpen = true,
            Journal = new CashJournalSummary(
                [
                    new CashJournalSale(
                        "T-1",
                        new DateTime(2026, 11, 5, 8, 15, 0, DateTimeKind.Utc),
                        25_000,
                        false,
                        20_000,
                        new Dictionary<string, long> { ["MVola"] = 5_000 },
                        20_000)
                ],
                10_000,
                20_000,
                new Dictionary<string, long> { ["MVola"] = 5_000 },
                5_000,
                0,
                30_000,
                1,
                0,
                25_000)
        };
        var viewModel = CreateViewModel(
            user, authorization, salesStore, cashStore, new HeldCartStore(), CreateCart(user, authorization));

        await viewModel.InitializeAsync(TestContext.Current.CancellationToken);

        Assert.True(viewModel.CanViewCurrentCashJournal);
        Assert.Single(viewModel.CashJournalSales);
        Assert.Equal("T-1", viewModel.CashJournalSales[0].TicketNumber);
        Assert.Equal(20_000, viewModel.CashJournalSales[0].CumulativeCashSalesAr);
        Assert.Equal(5_000, viewModel.CashJournal?.OtherPaymentsTotalAr);
        Assert.Equal(0, salesStore.HistoryReadCount);
        Assert.False(viewModel.CanViewHistory);
    }

    [Fact]
    public async Task ClosePreviousDaySession_AllowsOpeningCurrentDaySession()
    {
        var user = new TestCurrentUser(Role.Seller);
        var authorization = new AuthorizationService(user);
        var salesStore = new MemorySalesStore();
        var cashStore = new MemoryCashSessionStore
        {
            RequiresPreviousSessionClosure = true,
            CloseSnapshot = new CashSessionCloseSnapshot(7, 20_000, [], [])
        };
        var viewModel = CreateViewModel(
            user, authorization, salesStore, cashStore, new HeldCartStore(), CreateCart(user, authorization));

        await viewModel.InitializeAsync(TestContext.Current.CancellationToken);
        viewModel.CashDenominationCounts.Single(item => item.DenominationAr == 20_000).Count = 1;
        viewModel.FloatLeftAr = 20_000;
        await viewModel.RefreshCashClosePreviewCommand.ExecuteAsync(null);

        Assert.True(viewModel.CanCloseCashSession);
        Assert.Equal(20_000, viewModel.CashClosePreview?.ExpectedCashAr);

        await viewModel.CloseCashSessionCommand.ExecuteAsync(null);

        Assert.False(viewModel.RequiresPreviousSessionClosure);
        Assert.False(viewModel.HasOpenCashSession);
        Assert.True(viewModel.CanOpenCashSession);
        Assert.Equal(0, cashStore.LastRemittanceAr);
        Assert.True(viewModel.HasCashRemittanceSlip);
        Assert.Contains("T-2026-000001", viewModel.CashRemittanceSlipText);
        Assert.Contains(Strings.CashSlipExpected, viewModel.CashRemittanceSlipText);
        Assert.Contains(MoneyFormatter.FormatAriary(20_000), viewModel.CashRemittanceSlipText);
    }

    [Fact]
    public async Task CloseCashSession_RefreshesOwnerPendingRemittanceBadge()
    {
        var user = new TestCurrentUser(Role.Owner);
        var authorization = new AuthorizationService(user);
        var remittances = new MemoryCashRemittanceStore();
        var cashStore = new MemoryCashSessionStore
        {
            RequiresPreviousSessionClosure = true,
            CloseSnapshot = new CashSessionCloseSnapshot(7, 20_000, [], [])
        };
        var viewModel = CreateViewModel(
            user,
            authorization,
            new MemorySalesStore(),
            cashStore,
            new HeldCartStore(),
            CreateCart(user, authorization),
            remittances);

        await viewModel.InitializeAsync(TestContext.Current.CancellationToken);
        viewModel.CashDenominationCounts.Single(item => item.DenominationAr == 20_000).Count = 1;
        await viewModel.RefreshCashClosePreviewCommand.ExecuteAsync(null);
        await viewModel.CloseCashSessionCommand.ExecuteAsync(null);

        Assert.Equal(2, remittances.ReadCount);
    }

    [Fact]
    public async Task InitializeSeller_DoesNotLoadOrExposePendingRemittances()
    {
        var user = new TestCurrentUser(Role.Seller);
        var authorization = new AuthorizationService(user);
        var remittances = new MemoryCashRemittanceStore();
        var viewModel = CreateViewModel(
            user,
            authorization,
            new MemorySalesStore(),
            new MemoryCashSessionStore(),
            new HeldCartStore(),
            CreateCart(user, authorization),
            remittances);

        await viewModel.InitializeAsync(TestContext.Current.CancellationToken);

        Assert.False(viewModel.CanConfirmRemittances);
        Assert.Equal(0, viewModel.PendingCashRemittanceCount);
        Assert.Equal(0, remittances.ReadCount);
    }

    [Fact]
    public async Task PrintCashDailySummary_DisablesCommandWhilePrinterIsBusy()
    {
        var user = new TestCurrentUser(Role.Seller);
        var authorization = new AuthorizationService(user);
        var printer = new MemoryReceiptPrinter
        {
            PrintCompletion = new TaskCompletionSource<Result>()
        };
        var cashStore = new MemoryCashSessionStore
        {
            Journal = new CashJournalSummary([], 20_000, 95_000, new Dictionary<string, long>(), 0, 0, 115_000, 2, 0, 95_000)
        };
        var salesStore = new MemorySalesStore();
        var viewModel = CreateViewModel(
            user,
            authorization,
            salesStore,
            cashStore,
            new HeldCartStore(),
            CreateCart(user, authorization),
            receiptPrinter: printer);

        await viewModel.InitializeAsync(TestContext.Current.CancellationToken);
        Assert.True(viewModel.PrintCashDailySummaryCommand.CanExecute(null));

        var printTask = viewModel.PrintCashDailySummaryCommand.ExecuteAsync(null);

        Assert.True(viewModel.IsBusy);
        Assert.False(viewModel.PrintCashDailySummaryCommand.CanExecute(null));
        printer.PrintCompletion.SetResult(Result.Success());
        await printTask;

        Assert.False(viewModel.IsBusy);
        Assert.Equal(1, printer.PrintCount);
    }

    [Fact]
    public async Task InitializeOwner_ShowsPendingBadgeAndConfirmationRemovesItem()
    {
        var user = new TestCurrentUser(Role.Owner);
        var authorization = new AuthorizationService(user);
        var remittances = new MemoryCashRemittanceStore();
        var viewModel = CreateViewModel(
            user,
            authorization,
            new MemorySalesStore(),
            new MemoryCashSessionStore(),
            new HeldCartStore(),
            CreateCart(user, authorization),
            remittances);

        await viewModel.InitializeAsync(TestContext.Current.CancellationToken);

        Assert.True(viewModel.CanConfirmRemittances);
        Assert.Equal(1, viewModel.PendingCashRemittanceCount);
        Assert.True(viewModel.HasPendingCashRemittances);
        await viewModel.ConfirmCashRemittanceCommand.ExecuteAsync(viewModel.PendingCashRemittances[0]);

        Assert.Equal(0, viewModel.PendingCashRemittanceCount);
        Assert.False(viewModel.HasPendingCashRemittances);
        Assert.Equal(1, remittances.ConfirmationCount);
    }

    private static SalesOperationsViewModel CreateViewModel(
        ICurrentUser user,
        IAuthorizationService authorization,
        MemorySalesStore salesStore,
        MemoryCashSessionStore cashStore,
        HeldCartStore heldCarts,
        PosCartViewModel cart,
        MemoryCashRemittanceStore? remittanceStore = null,
        MemoryReceiptStore? receiptStore = null,
        MemoryReceiptPrinter? receiptPrinter = null,
        MemoryInvoiceFileDelivery? invoiceFileDelivery = null,
        DateOnly? businessDate = null)
    {
        remittanceStore ??= new MemoryCashRemittanceStore();
        receiptStore ??= new MemoryReceiptStore(() => salesStore.CompletedSaleCount);
        receiptPrinter ??= new MemoryReceiptPrinter();
        invoiceFileDelivery ??= new MemoryInvoiceFileDelivery();
        var clock = new FixedClock(businessDate);
        var discountPolicy = new GetCartDiscountPolicyHandler(
            new MemoryDiscountStore(),
            authorization,
            user);
        var completeSale = new CompleteSaleHandler(
            salesStore,
            authorization,
            user,
            clock,
            discountPolicy);
        return new SalesOperationsViewModel(
            new OpenCashSessionHandler(cashStore, authorization, user, clock),
            new CloseCashSessionHandler(
                cashStore,
                new MemoryCashSessionBackup(),
                authorization,
                user,
                clock),
            new RecordCashMovementHandler(cashStore, authorization, user, clock),
            new CashJournalHandler(cashStore, authorization, clock),
            new CashRemittanceHandler(remittanceStore, authorization, user, clock),
            completeSale,
            new PrintSaleReceiptHandler(
                receiptStore,
                receiptPrinter,
                authorization,
                user),
            new IssueInvoiceHandler(
                new MemoryInvoiceStore(),
                new MemoryInvoicePdfRenderer(),
                authorization,
                user,
                clock),
            invoiceFileDelivery,
            new ListPaymentMethodsHandler(salesStore, authorization),
            new HoldCartHandler(heldCarts, authorization, clock),
            new ResumeHeldCartHandler(heldCarts, salesStore, authorization, clock),
            new CancelSaleHandler(salesStore, authorization, user, clock),
            new SalesHistoryHandler(salesStore, authorization),
            new ListUsersHandler(new EmptyIdentityStore(), authorization),
            heldCarts,
            user,
            cart,
            new PrintCashReportHandler(
                receiptPrinter,
                new MemoryPrinterSettingsStore(),
                authorization),
            clock);
    }

    private static PosCartViewModel CreateCart(ICurrentUser user, IAuthorizationService authorization)
    {
        var catalog = new EmptyCatalogStore();
        var imageStorage = new EmptyImageStorage();
        var productList = new ProductListViewModel(
            new ListProductsHandler(catalog, authorization),
            new ProductLifecycleHandler(catalog, authorization, user, new FixedClock()),
            imageStorage);
        var policy = new GetCartDiscountPolicyHandler(
            new MemoryDiscountStore(),
            authorization,
            user);
        return new PosCartViewModel(productList, policy);
    }

    private sealed class TestCurrentUser(Role role) : ICurrentUser
    {
        public long Id => 42;

        public Role Role { get; } = role;

        public bool MustChangePassword => false;
    }

    private sealed class MemoryReceiptStore(Func<int> completedSaleCount) : IReceiptStore
    {
        public int ReadCount { get; private set; }
        public int ReprintCount { get; private set; }
        public int CompletedSaleCountAtRead { get; private set; }
        public long LastSaleId { get; private set; }
        public PrinterSettings PrinterSettings { get; set; } = new("Thermal-80", 42, 19, 858);

        public Task<ReceiptPrintData?> GetAsync(
            long saleId,
            long actorUserId,
            bool isOwner,
            CancellationToken cancellationToken,
            bool isDuplicate = false)
        {
            ReadCount++;
            LastSaleId = saleId;
            CompletedSaleCountAtRead = completedSaleCount();
            return Task.FromResult<ReceiptPrintData?>(new ReceiptPrintData(
                new ReceiptSaleData(
                    new ReceiptShopData("Boutique U", null, null, null, null),
                    "T-2026-000001",
                    new DateOnly(2026, 11, 5),
                    new TimeOnly(11, 0),
                    "Vendeur",
                    25_000,
                    0,
                    25_000,
                    [new ReceiptLineData("Produit", 1, 25_000, 25_000)],
                    [new ReceiptPaymentData("Espèces", 25_000, true, 25_000, 0, null)],
                    null),
                PrinterSettings));
        }

        public Task RecordReprintAsync(
            long saleId,
            long actorUserId,
            CancellationToken cancellationToken)
        {
            ReprintCount++;
            return Task.CompletedTask;
        }
    }

    private sealed class MemoryPrinterSettingsStore : IPrinterSettingsStore
    {
        public Task<PrinterSettings> GetAsync(CancellationToken cancellationToken) =>
            Task.FromResult(new PrinterSettings("Thermal-80", 42, 19, 858));

        public Task SaveAsync(PrinterSettings settings, CancellationToken cancellationToken) =>
            Task.CompletedTask;
    }

    private sealed class MemoryReceiptPrinter : IReceiptPrinter
    {
        public int PrintCount { get; private set; }
        public Result PrintResult { get; set; } = Result.Success();
        public TaskCompletionSource<Result>? PrintCompletion { get; init; }

        public Task<Result> PrintAsync(
            ReceiptDocument document,
            PrinterSettings settings,
            CancellationToken cancellationToken)
        {
            PrintCount++;
            return PrintCompletion?.Task ?? Task.FromResult(PrintResult);
        }
    }

    private sealed class MemoryInvoiceStore : IInvoiceStore
    {
        public Task<Result<InvoiceData>> CreateOrGetAsync(
            long saleId,
            InvoiceCustomerDetails customer,
            long actorUserId,
            bool isOwner,
            DateOnly businessDate,
            DateTime issuedAtUtc,
            CancellationToken cancellationToken) =>
            Task.FromResult(Result<InvoiceData>.Success(new InvoiceData(
                1,
                saleId,
                "F-2026-00001",
                businessDate,
                customer.Name,
                customer.Nif,
                customer.Address,
                "Boutique U",
                null,
                null,
                null,
                null,
                25_000,
                0,
                25_000,
                false,
                [],
                [])));
    }

    private sealed class MemoryInvoicePdfRenderer : IInvoicePdfRenderer
    {
        public Result<byte[]> Render(InvoiceDocument document) =>
            Result<byte[]>.Success([1, 2, 3]);
    }

    private sealed class MemoryInvoiceFileDelivery : IInvoiceFileDelivery
    {
        private int _resultIndex;

        public TaskCompletionSource<Result>? DeliveryCompletion { get; init; }

        public IReadOnlyList<Result> Results { get; init; } = [Result.Success()];

        public int DeliveryCount { get; private set; }

        public Task<Result> SaveAndOpenAsync(
            InvoicePdfFile invoice,
            CancellationToken cancellationToken)
        {
            DeliveryCount++;
            if (DeliveryCompletion is not null)
            {
                return DeliveryCompletion.Task;
            }

            var result = Results[Math.Min(_resultIndex, Results.Count - 1)];
            _resultIndex++;
            return Task.FromResult(result);
        }
    }

    private sealed class FixedClock(DateOnly? businessDate = null) : IBusinessClock
    {
        public DateTime UtcNow => Today.ToDateTime(new TimeOnly(8, 0), DateTimeKind.Utc);

        public DateOnly Today => businessDate ?? new DateOnly(2026, 11, 5);

        public DateOnly ToBusinessDate(DateTime utc) => DateOnly.FromDateTime(utc);
    }

    private sealed class MemoryCashSessionStore : ICashSessionStore
    {
        public long LastOpeningFloat { get; private set; }

        public bool IsOpen { get; set; }

        public bool RequiresPreviousSessionClosure { get; set; }

        public DateOnly? OpenSessionBusinessDate { get; set; }

        public CashSessionCloseSnapshot? CloseSnapshot { get; set; }

        public CashJournalSummary? Journal { get; set; }

        public long LastRemittanceAr { get; private set; }

        public CashMovementType LastMovementType { get; private set; }

        public long LastMovementAmountAr { get; private set; }

        public string LastMovementReason { get; private set; } = string.Empty;

        public Task<CashSessionStatus> GetSessionStatusAsync(
            DateOnly businessDate,
            CancellationToken cancellationToken) =>
            Task.FromResult(new CashSessionStatus(
                IsOpen || RequiresPreviousSessionClosure ? 1 : null,
                IsOpen,
                RequiresPreviousSessionClosure,
                OpenSessionBusinessDate: OpenSessionBusinessDate));

        public Task<CashJournalSummary?> GetCurrentJournalAsync(
            DateOnly businessDate,
            CancellationToken cancellationToken) =>
            Task.FromResult(Journal);

        public Task<CashSessionOpenOutcome> OpenAsync(
            long openingFloatAr,
            long actorUserId,
            DateTime openedAtUtc,
            DateOnly businessDate,
            CancellationToken cancellationToken)
        {
            LastOpeningFloat = openingFloatAr;
            IsOpen = true;
            OpenSessionBusinessDate = businessDate;
            return Task.FromResult(CashSessionOpenOutcome.Succeeded);
        }

        public Task<CashSessionCloseSnapshot?> GetCloseSnapshotAsync(CancellationToken cancellationToken) =>
            Task.FromResult(CloseSnapshot);

        public Task<(CashSessionCloseOutcome Outcome, UTech.Domain.Cash.CashDueSummary? Summary)> CloseAsync(
            long countedCashAr,
            long floatLeftAr,
            string varianceReason,
            long actorUserId,
            DateTime closedAtUtc,
            CancellationToken cancellationToken)
        {
            if (CloseSnapshot is null)
            {
                return Task.FromResult<(CashSessionCloseOutcome, CashDueSummary?)>(
                    (CashSessionCloseOutcome.NoOpenSession, null));
            }

            var summary = CashDueCalculator.Calculate(
                CloseSnapshot.OpeningFloatAr,
                CloseSnapshot.Payments,
                CloseSnapshot.CashMovementsAr,
                countedCashAr,
                floatLeftAr) with
            {
                CashSessionId = 1,
                BusinessDate = new DateOnly(2026, 11, 5),
                SellerDisplayName = "Vendeur",
                TicketNumbers = ["T-2026-000001"]
            };
            LastRemittanceAr = summary.RemittanceAr;
            CloseSnapshot = null;
            RequiresPreviousSessionClosure = false;
            IsOpen = false;
            return Task.FromResult<(CashSessionCloseOutcome, CashDueSummary?)>(
                (CashSessionCloseOutcome.Succeeded, summary));
        }

        public Task<CashMovementRecordOutcome> RecordMovementAsync(
            CashMovementType type,
            long amountAr,
            string reason,
            long actorUserId,
            DateTime createdAtUtc,
            CancellationToken cancellationToken)
        {
            LastMovementType = type;
            LastMovementAmountAr = amountAr;
            LastMovementReason = reason;
            return Task.FromResult(CashMovementRecordOutcome.Succeeded);
        }
    }

    private sealed class MemoryCashSessionBackup : ICashSessionBackup
    {
        public Task<Result<string>> CreateAfterCloseAsync(CancellationToken cancellationToken) =>
            Task.FromResult(Result<string>.Success("backup.db"));
    }

    private sealed class MemoryCashRemittanceStore : ICashRemittanceStore
    {
        private readonly List<PendingCashRemittance> _pending =
            [new(7, 3, new DateOnly(2026, 11, 4), 91_000)];

        public int ReadCount { get; private set; }

        public int ConfirmationCount { get; private set; }

        public Task<IReadOnlyList<PendingCashRemittance>> GetPendingAsync(
            CancellationToken cancellationToken)
        {
            ReadCount++;
            return Task.FromResult<IReadOnlyList<PendingCashRemittance>>(_pending.ToArray());
        }

        public Task<CashRemittanceConfirmationOutcome> ConfirmReceivedAsync(
            long remittanceId,
            long ownerId,
            DateTime confirmedAtUtc,
            CancellationToken cancellationToken)
        {
            ConfirmationCount++;
            _pending.RemoveAll(item => item.RemittanceId == remittanceId);
            return Task.FromResult(CashRemittanceConfirmationOutcome.Succeeded);
        }
    }

    private sealed class MemorySalesStore : ISalesStore
    {
        public int HistoryReadCount { get; private set; }
        public int CompletedSaleCount { get; private set; }
        public List<SaleHistoryItem> HistoryItems { get; } = [];

        public CheckoutSnapshot CheckoutSnapshot { get; set; } =
            new(null, null, false, [], []);
        public CompleteSaleSaveOutcome SaveOutcome { get; set; } = CompleteSaleSaveOutcome.Succeeded;

        public Task<IReadOnlyList<PaymentMethodOption>> GetActivePaymentMethodsAsync(
            CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<PaymentMethodOption>>(
                [new PaymentMethodOption(1, "CASH", "Espèces", true, false, true)]);

        public Task<CheckoutSnapshot> GetCheckoutSnapshotAsync(
            IReadOnlyCollection<long> variantIds,
            IReadOnlyCollection<long> paymentMethodIds,
            CancellationToken cancellationToken) =>
            Task.FromResult(CheckoutSnapshot);

        public Task<(CompleteSaleSaveOutcome Outcome, CompletedSale? Sale)> CompleteSaleAsync(
            CompleteSaleCommit commit,
            CancellationToken cancellationToken)
        {
            if (SaveOutcome != CompleteSaleSaveOutcome.Succeeded)
            {
                return Task.FromResult<(CompleteSaleSaveOutcome, CompletedSale?)>((SaveOutcome, null));
            }

            CompletedSaleCount++;
            return Task.FromResult<(CompleteSaleSaveOutcome, CompletedSale?)>(
                (CompleteSaleSaveOutcome.Succeeded, new CompletedSale(1, "T-2026-000001", commit.TotalAr)));
        }

        public Task<SaleCancellationOutcome> CancelAsync(
            SaleCancellationCommand command,
            long actorUserId,
            DateTime cancelledAtUtc,
            DateOnly businessDate,
            CancellationToken cancellationToken) =>
            Task.FromResult(SaleCancellationOutcome.Succeeded);

        public Task<PagedSalesHistory> GetHistoryAsync(
            SalesHistoryQuery query,
            CancellationToken cancellationToken)
        {
            HistoryReadCount++;
            var items = HistoryItems
                .Skip(query.PageIndex * query.PageSize)
                .Take(query.PageSize)
                .ToList();
            return Task.FromResult(new PagedSalesHistory(
                items,
                HistoryItems.Count,
                query.PageIndex,
                query.PageSize));
        }

        public Task<SaleHistoryDetail?> GetDetailAsync(long saleId, CancellationToken cancellationToken) =>
            Task.FromResult<SaleHistoryDetail?>(null);
    }

    private sealed class MemoryDiscountStore : ICartDiscountPolicyStore
    {
        public Task<int> GetMaximumSellerDiscountBasisPointsAsync(CancellationToken cancellationToken) =>
            Task.FromResult(500);
    }

    private sealed class EmptyIdentityStore : IIdentityStore
    {
        public Task<bool> HasUsersAsync(CancellationToken cancellationToken) => Task.FromResult(true);

        public Task<string?> GetShopNameAsync(CancellationToken cancellationToken) =>
            Task.FromResult<string?>(null);

        public Task<User?> FindByUsernameAsync(string username, CancellationToken cancellationToken) =>
            Task.FromResult<User?>(null);

        public Task<bool> CreateInitialOwnerAsync(
            User owner,
            ShopProfile shopProfile,
            CancellationToken cancellationToken) => Task.FromResult(false);

        public Task RecordSignInAttemptAsync(
            User? user,
            bool succeeded,
            DateTime atUtc,
            CancellationToken cancellationToken) => Task.CompletedTask;

        public Task<IReadOnlyList<UserSummary>> ListUsersAsync(CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<UserSummary>>([]);

        public Task<UserChangeOutcome> CreateUserAsync(
            User user,
            long actorUserId,
            CancellationToken cancellationToken) =>
            Task.FromResult(UserChangeOutcome.Succeeded);

        public Task<UserChangeOutcome> DeactivateUserAsync(
            long userId,
            long actorUserId,
            DateTime atUtc,
            CancellationToken cancellationToken) =>
            Task.FromResult(UserChangeOutcome.Succeeded);

        public Task<UserChangeOutcome> ChangeUserRoleAsync(
            long userId,
            Role role,
            long actorUserId,
            DateTime atUtc,
            CancellationToken cancellationToken) =>
            Task.FromResult(UserChangeOutcome.Succeeded);

        public Task<UserChangeOutcome> ResetUserPasswordAsync(
            long userId,
            PasswordHash passwordHash,
            long actorUserId,
            DateTime atUtc,
            CancellationToken cancellationToken) =>
            Task.FromResult(UserChangeOutcome.Succeeded);

        public Task<UserChangeOutcome> CompletePasswordChangeAsync(
            long userId,
            PasswordHash passwordHash,
            DateTime atUtc,
            CancellationToken cancellationToken) =>
            Task.FromResult(UserChangeOutcome.Succeeded);
    }

    private sealed class EmptyCatalogStore : ICatalogStore, IProductLifecycleStore
    {
        public Task<CatalogOptions> GetOptionsAsync(CancellationToken cancellationToken) =>
            Task.FromResult(new CatalogOptions([], [], []));

        public Task<CatalogCreationResult> CreateProductAsync(
            CreateProductCommand command,
            long actorUserId,
            DateTime createdAtUtc,
            CancellationToken cancellationToken) =>
            Task.FromResult(new CatalogCreationResult(CatalogSaveOutcome.SequenceExhausted, null));

        public Task<PagedCatalogProducts> GetProductsAsync(
            ProductListQuery query,
            CancellationToken cancellationToken) =>
            Task.FromResult(new PagedCatalogProducts([], 0, query.PageIndex, query.PageSize));

        public Task<IReadOnlyList<CatalogVariantItem>> GetVariantsAsync(
            long productId,
            CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<CatalogVariantItem>>([]);

        public Task<CatalogLifecycleOutcome> DeactivateProductAsync(
            long productId,
            long actorUserId,
            DateTime atUtc,
            CancellationToken cancellationToken) =>
            Task.FromResult(CatalogLifecycleOutcome.Succeeded);

        public Task<CatalogLifecycleOutcome> DeactivateVariantAsync(
            long variantId,
            long actorUserId,
            DateTime atUtc,
            CancellationToken cancellationToken) =>
            Task.FromResult(CatalogLifecycleOutcome.Succeeded);
    }

    private sealed class EmptyImageStorage : IProductImageStorage
    {
        public Result<ProductImageFiles> Store(string sourcePath) =>
            Result<ProductImageFiles>.Failure(new Error("not-used", "Not used."));

        public void Delete(ProductImageFiles image) =>
            throw new NotSupportedException();

        public string GetAbsolutePath(string relativePath) => relativePath;
    }
}
