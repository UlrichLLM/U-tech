using Shouldly;
using UTech.Application.Abstractions;
using UTech.Application.Authorization;
using UTech.Application.Features.Cash;
using UTech.Application.Features.Sales;
using UTech.Domain.Cash;
using UTech.Domain.Identity;

namespace UTech.Application.Tests.Sales;

public sealed class SalesWorkflowHandlerTests
{
    [Fact]
    public async Task OpenCashSession_OwnerCanOpenAndReadOpenSession()
    {
        var user = new TestCurrentUser(Role.Owner);
        var store = new TestCashSessionStore();
        var handler = new OpenCashSessionHandler(store, new AuthorizationService(user), user, new FixedClock());

        var opened = await handler.ExecuteAsync(new OpenCashSessionCommand(12_000), CancellationToken.None);
        var session = await handler.GetSessionStatusAsync(CancellationToken.None);

        opened.IsSuccess.ShouldBeTrue();
        store.OpeningFloatAr.ShouldBe(12_000);
        store.ActorUserId.ShouldBe(user.Id);
        session.Value.OpenSessionId.ShouldBe(42);
        session.Value.IsOpenForBusinessDate.ShouldBeTrue();
    }

    [Fact]
    public async Task OpenCashSession_RefusesSellerAndNegativeFloatAndReportsAlreadyOpen()
    {
        var seller = new TestCurrentUser(Role.Seller);
        var sellerStore = new TestCashSessionStore();
        var sellerHandler = new OpenCashSessionHandler(
            sellerStore, new AuthorizationService(seller), seller, new FixedClock());
        var sellerOpened = await sellerHandler.ExecuteAsync(new OpenCashSessionCommand(0), CancellationToken.None);
        sellerOpened.IsSuccess.ShouldBeTrue();
        sellerStore.OpenCount.ShouldBe(1);

        var owner = new TestCurrentUser(Role.Owner);
        var store = new TestCashSessionStore { OpenOutcome = CashSessionOpenOutcome.AlreadyOpen };
        var handler = new OpenCashSessionHandler(store, new AuthorizationService(owner), owner, new FixedClock());
        var negative = await handler.ExecuteAsync(new OpenCashSessionCommand(-1), CancellationToken.None);
        var alreadyOpen = await handler.ExecuteAsync(new OpenCashSessionCommand(0), CancellationToken.None);

        negative.Error.Code.ShouldBe("Cash.Session.InvalidOpeningFloat");
        store.OpenCount.ShouldBe(1);
        alreadyOpen.Error.Code.ShouldBe("Cash.Session.AlreadyOpen");

        var previousDayStore = new TestCashSessionStore
        {
            OpenOutcome = CashSessionOpenOutcome.PreviousSessionRequiresClosure
        };
        var previousDayHandler = new OpenCashSessionHandler(
            previousDayStore, new AuthorizationService(owner), owner, new FixedClock());
        var previousDay = await previousDayHandler.ExecuteAsync(
            new OpenCashSessionCommand(0),
            CancellationToken.None);

        previousDay.Error.Code.ShouldBe("Cash.Session.PreviousDayRequiresClosure");
    }

    [Fact]
    public async Task OpenCashSession_RequiresOwnerToReadSession()
    {
        var seller = new TestCurrentUser(Role.Seller, 0);
        var handler = new OpenCashSessionHandler(
            new TestCashSessionStore(), new AuthorizationService(seller), seller, new FixedClock());

        var result = await handler.GetSessionStatusAsync(CancellationToken.None);

        result.IsSuccess.ShouldBeFalse();
        result.Error.Code.ShouldBe("Auth.Forbidden");
    }

    [Fact]
    public async Task PaymentMethods_AreAvailableToSellerButNotUnauthenticatedUser()
    {
        var store = new TestSalesStore();
        var seller = new TestCurrentUser(Role.Seller);
        var handler = new ListPaymentMethodsHandler(store, new AuthorizationService(seller));

        var result = await handler.ExecuteAsync(CancellationToken.None);
        var unauthenticated = new ListPaymentMethodsHandler(
            store, new AuthorizationService(new TestCurrentUser(Role.Seller, 0)));
        var forbidden = await unauthenticated.ExecuteAsync(CancellationToken.None);

        result.IsSuccess.ShouldBeTrue();
        result.Value.Count.ShouldBe(1);
        forbidden.Error.Code.ShouldBe("Auth.Forbidden");
        store.PaymentMethodReadCount.ShouldBe(1);
    }

    [Fact]
    public void HoldCart_ValidatesAndKeepsCartInMemory()
    {
        var owner = new TestCurrentUser(Role.Owner);
        var store = new HeldCartStore();
        var handler = new HoldCartHandler(store, new AuthorizationService(owner), new FixedClock());
        var held = handler.Execute(new HoldCartCommand([new HeldCartLine(10, 2, 0, 0)], 0, 0));
        var empty = handler.Execute(new HoldCartCommand([], 0, 0));
        var invalid = handler.Execute(new HoldCartCommand([new HeldCartLine(0, 1, 0, 0)], 0, 0));
        var duplicate = handler.Execute(new HoldCartCommand(
            [new HeldCartLine(10, 1, 0, 0), new HeldCartLine(10, 2, 0, 0)], 0, 0));
        var invalidDiscount = handler.Execute(new HoldCartCommand([new HeldCartLine(10, 1, 0, 0)], 10_001, 0));
        var negativeDiscount = handler.Execute(new HoldCartCommand([new HeldCartLine(10, 1, 0, 0)], 0, -1));
        var seller = new TestCurrentUser(Role.Seller, 0);
        var forbidden = new HoldCartHandler(store, new AuthorizationService(seller), new FixedClock())
            .Execute(new HoldCartCommand([new HeldCartLine(10, 1, 0, 0)], 0, 0));

        held.IsSuccess.ShouldBeTrue();
        held.Value.Lines[0].Quantity.ShouldBe(2);
        store.List().Count.ShouldBe(1);
        empty.Error.Code.ShouldBe("Sales.HoldCart.Invalid");
        invalid.Error.Code.ShouldBe("Sales.HoldCart.Invalid");
        duplicate.Error.Code.ShouldBe("Sales.HoldCart.Invalid");
        invalidDiscount.Error.Code.ShouldBe("Sales.HoldCart.Invalid");
        negativeDiscount.Error.Code.ShouldBe("Sales.HoldCart.Invalid");
        forbidden.Error.Code.ShouldBe("Auth.Forbidden");
    }

    [Fact]
    public async Task ResumeHeldCart_RevalidatesSessionReferencesAndStockThenRefreshesSnapshots()
    {
        var heldStore = new HeldCartStore();
        var held = new HeldCart(
            Guid.NewGuid(), [new HeldCartLine(10, 2, 0, 0)], 0, 0, new FixedClock().UtcNow);
        heldStore.Hold(held);
        var salesStore = new TestSalesStore();
        salesStore.Snapshot = salesStore.Snapshot with { OpenCashSessionId = null };
        var owner = new TestCurrentUser(Role.Owner);
        var clock = new FixedClock();
        var handler = new ResumeHeldCartHandler(
            heldStore, salesStore, new AuthorizationService(owner), clock);

        var noSession = await handler.ExecuteAsync(held.Id, CancellationToken.None);
        salesStore.Snapshot = salesStore.Snapshot with
        {
            OpenCashSessionId = 42,
            OpenCashSessionBusinessDate = clock.Today.AddDays(-1)
        };
        var previousDaySession = await handler.ExecuteAsync(held.Id, CancellationToken.None);
        salesStore.Snapshot = salesStore.Snapshot with
        {
            OpenCashSessionBusinessDate = clock.Today
        };
        salesStore.Snapshot = salesStore.Snapshot with
        {
            Variants = [salesStore.Snapshot.Variants[0] with { QuantityOnHand = 1 }]
        };
        var insufficient = await handler.ExecuteAsync(held.Id, CancellationToken.None);
        salesStore.Snapshot = salesStore.Snapshot with
        {
            AllowNegativeStock = true,
            Variants = [salesStore.Snapshot.Variants[0] with { IsActive = false }]
        };
        var inactive = await handler.ExecuteAsync(held.Id, CancellationToken.None);
        salesStore.Snapshot = salesStore.Snapshot with
        {
            Variants = [salesStore.Snapshot.Variants[0] with { IsActive = true, ProductIsActive = false }]
        };
        var inactiveProduct = await handler.ExecuteAsync(held.Id, CancellationToken.None);
        salesStore.Snapshot = salesStore.Snapshot with
        {
            Variants = [salesStore.Snapshot.Variants[0] with
            {
                ProductIsActive = true,
                ProductName = "Actualisé",
                RetailPriceAr = 1200,
                QuantityOnHand = 8
            }]
        };
        var resumed = await handler.ExecuteAsync(held.Id, CancellationToken.None);

        noSession.Error.Code.ShouldBe("Sales.CashSession.Required");
        previousDaySession.Error.Code.ShouldBe("Sales.CashSession.Required");
        insufficient.Error.Code.ShouldBe("Sales.HoldCart.ReferenceUnavailable");
        inactive.Error.Code.ShouldBe("Sales.HoldCart.ReferenceUnavailable");
        inactiveProduct.Error.Code.ShouldBe("Sales.HoldCart.ReferenceUnavailable");
        resumed.IsSuccess.ShouldBeTrue();
        resumed.Value.Lines[0].ProductName.ShouldBe("Actualisé");
        resumed.Value.Lines[0].RetailUnitPriceAr.ShouldBe(1200);
        heldStore.List().ShouldBeEmpty();
    }

    [Fact]
    public async Task ResumeHeldCart_RejectsUnauthorizedMissingAndDeletedReferences()
    {
        var heldStore = new HeldCartStore();
        var held = new HeldCart(
            Guid.NewGuid(), [new HeldCartLine(10, 1, 0, 0)], 0, 0, new FixedClock().UtcNow);
        heldStore.Hold(held);
        var seller = new TestCurrentUser(Role.Seller, 0);
        var store = new TestSalesStore();
        var clock = new FixedClock();
        var unauthorized = new ResumeHeldCartHandler(
            heldStore, store, new AuthorizationService(seller), clock);
        var forbidden = await unauthorized.ExecuteAsync(held.Id, CancellationToken.None);
        var owner = new TestCurrentUser(Role.Owner);
        var handler = new ResumeHeldCartHandler(
            heldStore, store, new AuthorizationService(owner), clock);
        var missingCart = await handler.ExecuteAsync(Guid.NewGuid(), CancellationToken.None);
        store.Snapshot = store.Snapshot with { OpenCashSessionId = 42, Variants = [] };
        var deletedReference = await handler.ExecuteAsync(held.Id, CancellationToken.None);

        forbidden.Error.Code.ShouldBe("Auth.Forbidden");
        missingCart.Error.Code.ShouldBe("Sales.HoldCart.NotFound");
        deletedReference.Error.Code.ShouldBe("Sales.HoldCart.ReferenceUnavailable");
    }

    [Fact]
    public async Task CompleteSale_RejectsInvalidAndUnavailableRequestsBeforeSaving()
    {
        var owner = new TestCurrentUser(Role.Owner);
        var store = new TestSalesStore();
        var handler = CreateCompleteSaleHandler(store, owner);
        var noLines = await handler.ExecuteAsync(Command([], [CashPayment(1000)]), CancellationToken.None);
        var noPayments = await handler.ExecuteAsync(Command([Line(1)], []), CancellationToken.None);
        var badQuantity = await handler.ExecuteAsync(Command([Line(0)], [CashPayment(1000)]), CancellationToken.None);
        var duplicateLines = await handler.ExecuteAsync(
            Command([Line(1), Line(1)], [CashPayment(2000)]), CancellationToken.None);
        store.Snapshot = store.Snapshot with { OpenCashSessionId = null };
        var closed = await handler.ExecuteAsync(Command([Line(1)], [CashPayment(1000)]), CancellationToken.None);
        store.Snapshot = store.Snapshot with { OpenCashSessionId = 42, Variants = [] };
        var missing = await handler.ExecuteAsync(Command([Line(1)], [CashPayment(1000)]), CancellationToken.None);
        store.Snapshot = store.Snapshot with
        {
            Variants = [TestSalesStore.DefaultVariant with { IsActive = false }]
        };
        var inactive = await handler.ExecuteAsync(Command([Line(1)], [CashPayment(1000)]), CancellationToken.None);

        noLines.Error.Code.ShouldBe("Sales.Cart.Invalid");
        noPayments.Error.Code.ShouldBe("Sales.Cart.Invalid");
        badQuantity.Error.Code.ShouldBe("Sales.Cart.Invalid");
        duplicateLines.Error.Code.ShouldBe("Sales.Cart.Invalid");
        closed.Error.Code.ShouldBe("Sales.CashSession.Required");
        missing.Error.Code.ShouldBe("Sales.Variant.Unavailable");
        inactive.Error.Code.ShouldBe("Sales.Variant.Unavailable");
        store.CompleteSaleCount.ShouldBe(0);
    }

    [Fact]
    public async Task CompleteSale_ValidatesStockDiscountAndPayment()
    {
        var seller = new TestCurrentUser(Role.Seller);
        var store = new TestSalesStore();
        var handler = CreateCompleteSaleHandler(store, seller, maximumDiscount: 0);
        store.Snapshot = store.Snapshot with
        {
            Variants = [TestSalesStore.DefaultVariant with { QuantityOnHand = 0 }]
        };
        var insufficient = await handler.ExecuteAsync(Command([Line(1)], [CashPayment(1000)]), CancellationToken.None);
        store.Snapshot = store.Snapshot with
        {
            AllowNegativeStock = true,
            Variants = [TestSalesStore.DefaultVariant]
        };
        var exceededDiscount = await handler.ExecuteAsync(
            Command([Line(1, discountBasisPoints: 100)], [CashPayment(990)]), CancellationToken.None);
        var missingReference = await handler.ExecuteAsync(
            Command([Line(1)], [new SalePayment(2, 1000, null, " ")]), CancellationToken.None);

        insufficient.Error.Code.ShouldBe("Sales.Stock.Insufficient");
        exceededDiscount.Error.Code.ShouldBe("Sales.Discount.ExceedsSellerLimit");
        missingReference.Error.Code.ShouldBe("Sales.Payment.ReferenceRequired");
        store.CompleteSaleCount.ShouldBe(0);
    }

    [Fact]
    public async Task CompleteSale_UsesSnapshotsAndMapsPersistenceOutcomes()
    {
        var owner = new TestCurrentUser(Role.Owner);
        var store = new TestSalesStore();
        var handler = CreateCompleteSaleHandler(store, owner);
        var success = await handler.ExecuteAsync(
            Command([Line(3)], [CashPayment(2100, tendered: 2500)]), CancellationToken.None);

        success.IsSuccess.ShouldBeTrue();
        store.LastCommit!.Lines[0].UnitPriceAr.ShouldBe(700);
        store.LastCommit.Lines[0].LineTotalAr.ShouldBe(2100);
        store.LastCommit.Payments[0].ChangeAr.ShouldBe(400);
        store.LastCommit.ActorUserId.ShouldBe(owner.Id);

        var outcomes = new (CompleteSaleSaveOutcome Outcome, string ErrorCode)[]
        {
            (CompleteSaleSaveOutcome.CashSessionClosed, "Sales.CashSession.Required"),
            (CompleteSaleSaveOutcome.VariantUnavailable, "Sales.Variant.Unavailable"),
            (CompleteSaleSaveOutcome.InsufficientStock, "Sales.Stock.Insufficient"),
            (CompleteSaleSaveOutcome.CatalogChanged, "Sales.Catalog.Changed"),
            (CompleteSaleSaveOutcome.PaymentMethodUnavailable, "Sales.Payment.MethodInactive")
        };
        foreach (var (outcome, errorCode) in outcomes)
        {
            store.SaveOutcome = outcome;
            var result = await handler.ExecuteAsync(
                Command([Line(1)], [CashPayment(1000)]), CancellationToken.None);
            result.Error.Code.ShouldBe(errorCode);
        }
    }

    [Fact]
    public async Task CompleteSale_RequiresAuthorizationAndValidDiscountPolicy()
    {
        var unauthorized = new TestCurrentUser(Role.Seller, 0);
        var store = new TestSalesStore();
        var refused = await CreateCompleteSaleHandler(store, unauthorized)
            .ExecuteAsync(Command([Line(1)], [CashPayment(1000)]), CancellationToken.None);
        var invalidPolicy = await CreateCompleteSaleHandler(store, new TestCurrentUser(Role.Seller), -1)
            .ExecuteAsync(Command([Line(1)], [CashPayment(1000)]), CancellationToken.None);

        refused.Error.Code.ShouldBe("Auth.Forbidden");
        invalidPolicy.Error.Code.ShouldBe("Sales.Discount.InvalidLimit");
        store.CheckoutReadCount.ShouldBe(1);
    }

    [Fact]
    public async Task Cancellation_ValidatesCommandAndMapsAllOutcomes()
    {
        var owner = new TestCurrentUser(Role.Owner);
        var store = new TestSalesStore();
        var handler = new CancelSaleHandler(store, new AuthorizationService(owner), owner, new FixedClock());
        var invalidId = await handler.ExecuteAsync(new SaleCancellationCommand(0, "Raison valide", 1), CancellationToken.None);
        var invalidMethod = await handler.ExecuteAsync(new SaleCancellationCommand(1, "Raison valide", 0), CancellationToken.None);
        var longReason = await handler.ExecuteAsync(
            new SaleCancellationCommand(1, new string('x', 251), 1), CancellationToken.None);
        invalidId.Error.Code.ShouldBe("Sales.Cancellation.InvalidReason");
        invalidMethod.Error.Code.ShouldBe("Sales.Cancellation.InvalidReason");
        longReason.Error.Code.ShouldBe("Sales.Cancellation.InvalidReason");

        var expected = new (SaleCancellationOutcome Outcome, string ErrorCode)[]
        {
            (SaleCancellationOutcome.SaleNotFound, "Sales.Cancellation.NotFound"),
            (SaleCancellationOutcome.AlreadyCancelled, "Sales.Cancellation.AlreadyCancelled"),
            (SaleCancellationOutcome.CashSessionRequired, "Cash.Session.Required"),
            (SaleCancellationOutcome.RefundMethodUnavailable, "Sales.Payment.MethodInactive")
        };
        foreach (var (outcome, errorCode) in expected)
        {
            store.CancellationOutcome = outcome;
            var result = await handler.ExecuteAsync(
                new SaleCancellationCommand(1, "  Erreur de saisie  ", 1), CancellationToken.None);
            result.Error.Code.ShouldBe(errorCode);
            store.LastCancellation!.Reason.ShouldBe("Erreur de saisie");
        }
        store.CancellationOutcome = SaleCancellationOutcome.Succeeded;
        (await handler.ExecuteAsync(
            new SaleCancellationCommand(1, "Erreur de saisie", 1), CancellationToken.None)).IsSuccess.ShouldBeTrue();
    }

    [Fact]
    public async Task History_ValidatesOwnerFiltersAndDetails()
    {
        var owner = new TestCurrentUser(Role.Owner);
        var store = new TestSalesStore();
        var handler = new SalesHistoryHandler(store, new AuthorizationService(owner));
        var invalidQueries = new[]
        {
            new SalesHistoryQuery(null, null, null, null, -1, 25),
            new SalesHistoryQuery(null, null, null, null, 0, 0),
            new SalesHistoryQuery(null, null, null, null, 0, 101),
            new SalesHistoryQuery(null, new DateOnly(2026, 11, 6), new DateOnly(2026, 11, 5), null, 0, 25),
            new SalesHistoryQuery(null, null, null, 0, 0, 25),
            new SalesHistoryQuery(new string('x', 33), null, null, null, 0, 25)
        };
        foreach (var query in invalidQueries)
        {
            (await handler.ListAsync(query, CancellationToken.None)).Error.Code.ShouldBe("Sales.History.InvalidQuery");
        }
        (await handler.ListAsync(new SalesHistoryQuery(null, null, null, null, 0, 25), CancellationToken.None))
            .IsSuccess.ShouldBeTrue();
        (await handler.GetDetailAsync(0, CancellationToken.None)).Error.Code.ShouldBe("Sales.History.InvalidSale");
        (await handler.GetDetailAsync(1, CancellationToken.None)).Error.Code.ShouldBe("Sales.History.NotFound");
        store.Detail = new SaleHistoryDetail(
            1, "T-1", new DateOnly(2026, 11, 5), new DateTime(2026, 11, 5, 8, 0, 0, DateTimeKind.Utc),
            "Owner", 1000, 0, 1000, "Completed", [], []);
        (await handler.GetDetailAsync(1, CancellationToken.None)).IsSuccess.ShouldBeTrue();
    }

    private static CompleteSaleHandler CreateCompleteSaleHandler(
        TestSalesStore store,
        TestCurrentUser user,
        int maximumDiscount = 10_000)
    {
        var authorization = new AuthorizationService(user);
        var policy = new GetCartDiscountPolicyHandler(
            new TestDiscountPolicyStore(maximumDiscount), authorization, user);
        return new CompleteSaleHandler(store, authorization, user, new FixedClock(), policy);
    }

    private static CompleteSaleCommand Command(
        IReadOnlyList<SaleCartLine> lines,
        IReadOnlyList<SalePayment> payments) =>
        new(lines, 0, 0, payments);

    private static SaleCartLine Line(int quantity, int discountBasisPoints = 0) =>
        new(10, quantity, discountBasisPoints, 0);

    private static SalePayment CashPayment(long amount, long? tendered = null) =>
        new(1, amount, tendered ?? amount, null);

    private sealed class TestSalesStore : ISalesStore
    {
        public static SaleVariantSnapshot DefaultVariant { get; } =
            new(10, true, true, "SKU-10", "Produit · Rouge · M", "Produit", "Rouge M",
                20, 1000, 700, null, 300);

        public CheckoutSnapshot Snapshot { get; set; } = new(
            42,
            new DateOnly(2026, 11, 5),
            false,
            [DefaultVariant],
            [
                new SalePaymentMethodSnapshot(1, true, false, true),
                new SalePaymentMethodSnapshot(2, false, true, true)
            ]);

        public CompleteSaleSaveOutcome SaveOutcome { get; set; } = CompleteSaleSaveOutcome.Succeeded;

        public SaleCancellationOutcome CancellationOutcome { get; set; } = SaleCancellationOutcome.Succeeded;

        public SaleHistoryDetail? Detail { get; set; }

        public int CheckoutReadCount { get; private set; }

        public int PaymentMethodReadCount { get; private set; }

        public int CompleteSaleCount { get; private set; }

        public CompleteSaleCommit? LastCommit { get; private set; }

        public SaleCancellationCommand? LastCancellation { get; private set; }

        public Task<IReadOnlyList<PaymentMethodOption>> GetActivePaymentMethodsAsync(CancellationToken cancellationToken)
        {
            PaymentMethodReadCount++;
            return Task.FromResult<IReadOnlyList<PaymentMethodOption>>(
                [new PaymentMethodOption(1, "CASH", "Espèces", true, false, true)]);
        }

        public Task<CheckoutSnapshot> GetCheckoutSnapshotAsync(
            IReadOnlyCollection<long> variantIds,
            IReadOnlyCollection<long> paymentMethodIds,
            CancellationToken cancellationToken)
        {
            CheckoutReadCount++;
            return Task.FromResult(Snapshot);
        }

        public Task<(CompleteSaleSaveOutcome Outcome, CompletedSale? Sale)> CompleteSaleAsync(
            CompleteSaleCommit commit,
            CancellationToken cancellationToken)
        {
            CompleteSaleCount++;
            LastCommit = commit;
            return Task.FromResult((
                SaveOutcome,
                SaveOutcome == CompleteSaleSaveOutcome.Succeeded
                    ? new CompletedSale(1, "T-2026-000001", commit.TotalAr)
                    : null));
        }

        public Task<SaleCancellationOutcome> CancelAsync(
            SaleCancellationCommand command,
            long actorUserId,
            DateTime cancelledAtUtc,
            DateOnly businessDate,
            CancellationToken cancellationToken)
        {
            LastCancellation = command;
            return Task.FromResult(CancellationOutcome);
        }

        public Task<PagedSalesHistory> GetHistoryAsync(SalesHistoryQuery query, CancellationToken cancellationToken) =>
            Task.FromResult(new PagedSalesHistory([], 0, query.PageIndex, query.PageSize));

        public Task<SaleHistoryDetail?> GetDetailAsync(long saleId, CancellationToken cancellationToken) =>
            Task.FromResult(Detail);
    }

    private sealed class TestCashSessionStore : ICashSessionStore
    {
        public CashSessionOpenOutcome OpenOutcome { get; set; } = CashSessionOpenOutcome.Succeeded;

        public int OpenCount { get; private set; }

        public long? OpeningFloatAr { get; private set; }

        public long ActorUserId { get; private set; }

        public Task<CashSessionStatus> GetSessionStatusAsync(
            DateOnly businessDate,
            CancellationToken cancellationToken) =>
            Task.FromResult(new CashSessionStatus(42, true, false));

        public Task<CashJournalSummary?> GetCurrentJournalAsync(
            DateOnly businessDate,
            CancellationToken cancellationToken) =>
            Task.FromResult<CashJournalSummary?>(null);

        public Task<CashSessionOpenOutcome> OpenAsync(
            long openingFloatAr,
            long actorUserId,
            DateTime openedAtUtc,
            DateOnly businessDate,
            CancellationToken cancellationToken)
        {
            OpenCount++;
            OpeningFloatAr = openingFloatAr;
            ActorUserId = actorUserId;
            return Task.FromResult(OpenOutcome);
        }

        public Task<CashSessionCloseSnapshot?> GetCloseSnapshotAsync(CancellationToken cancellationToken) =>
            Task.FromResult<CashSessionCloseSnapshot?>(null);

        public Task<(CashSessionCloseOutcome Outcome, UTech.Domain.Cash.CashDueSummary? Summary)> CloseAsync(
            long countedCashAr,
            long floatLeftAr,
            string varianceReason,
            long actorUserId,
            DateTime closedAtUtc,
            CancellationToken cancellationToken) =>
            Task.FromResult<(CashSessionCloseOutcome, UTech.Domain.Cash.CashDueSummary?)>(
                (CashSessionCloseOutcome.NoOpenSession, null));

        public Task<CashMovementRecordOutcome> RecordMovementAsync(
            CashMovementType type,
            long amountAr,
            string reason,
            long actorUserId,
            DateTime createdAtUtc,
            CancellationToken cancellationToken) =>
            Task.FromResult(CashMovementRecordOutcome.Succeeded);
    }

    private sealed class TestDiscountPolicyStore(int maximumDiscount) : ICartDiscountPolicyStore
    {
        public Task<int> GetMaximumSellerDiscountBasisPointsAsync(CancellationToken cancellationToken) =>
            Task.FromResult(maximumDiscount);
    }

    private sealed class TestCurrentUser(Role role, long id = 42) : ICurrentUser
    {
        public long Id { get; } = id;

        public Role Role { get; } = role;

        public bool MustChangePassword => false;
    }

    private sealed class FixedClock : IBusinessClock
    {
        public DateTime UtcNow => new(2026, 11, 5, 8, 0, 0, DateTimeKind.Utc);

        public DateOnly Today => new(2026, 11, 5);

        public DateOnly ToBusinessDate(DateTime utc) => DateOnly.FromDateTime(utc);
    }
}
