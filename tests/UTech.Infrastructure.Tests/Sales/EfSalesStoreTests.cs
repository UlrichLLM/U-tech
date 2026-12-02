using System.IO;
using Microsoft.EntityFrameworkCore;
using Shouldly;
using UTech.Application.Abstractions;
using UTech.Application.Authorization;
using UTech.Application.Features.Catalog;
using UTech.Application.Features.Identity;
using UTech.Application.Features.Inventory;
using UTech.Application.Features.Invoices;
using UTech.Application.Features.Printing;
using UTech.Application.Features.Reports;
using UTech.Application.Features.Sales;
using UTech.Domain.Cash;
using UTech.Domain.Catalog;
using UTech.Domain.Identity;
using UTech.Domain.Inventory;
using UTech.Domain.Reporting;
using UTech.Infrastructure.Persistence;
using UTech.Infrastructure.Persistence.Entities;
using UTech.Infrastructure.Tests.Support;

namespace UTech.Infrastructure.Tests.Sales;

public sealed class EfSalesStoreTests
{
    private static readonly DateTime AtUtc = new(2026, 11, 5, 8, 0, 0, DateTimeKind.Utc);
    private static readonly DateOnly BusinessDate = new(2026, 11, 5);

    [Fact]
    public async Task Receipt_BR11LoadsCompletedSaleSnapshotsAndRestrictsSellerToOwnSale()
    {
        await using var database = new SqliteTestDatabase();
        await database.InitializeAsync();
        var ownerId = await CreateOwnerAsync(database);
        var variantId = await CreateVariantAsync(database, ownerId, stock: 1);
        await OpenSessionAsync(database, ownerId);
        await using var context = database.CreateContext();
        var completed = await CreateHandler(context, new TestCurrentUser(Role.Owner, ownerId))
            .ExecuteAsync(CreateCommand(variantId), TestContext.Current.CancellationToken);
        completed.IsSuccess.ShouldBeTrue();

        var settings = await context.ShopSettings.SingleAsync(TestContext.Current.CancellationToken);
        settings.ShopName = "Boutique test";
        settings.Address = "Lot 1";
        settings.Phone = "0340000000";
        settings.Nif = "NIF-1";
        settings.Stat = "STAT-1";
        settings.PrinterName = "Thermal-80";
        await context.SaveChangesAsync(TestContext.Current.CancellationToken);
        var store = new EfReceiptStore(context, new FixedBusinessClock());

        var receipt = await store.GetAsync(
            completed.Value.Id,
            ownerId + 1,
            isOwner: false,
            TestContext.Current.CancellationToken);
        var ownerReceipt = await store.GetAsync(
            completed.Value.Id,
            ownerId,
            isOwner: true,
            TestContext.Current.CancellationToken);

        receipt.ShouldBeNull();
        ownerReceipt.ShouldNotBeNull();
        ownerReceipt!.Sale.TicketNumber.ShouldBe(completed.Value.TicketNumber);
        ownerReceipt.Sale.BusinessDate.ShouldBe(BusinessDate);
        ownerReceipt.Sale.BusinessTime.ShouldBe(new TimeOnly(11, 0));
        ownerReceipt.Sale.SellerName.ShouldBe("Propriétaire");
        ownerReceipt.Sale.Shop.ShouldBe(new ReceiptShopData(
            "Boutique test",
            "Lot 1",
            "0340000000",
            "NIF-1",
            "STAT-1"));
        ownerReceipt.Sale.Lines.ShouldContain(line =>
            line.Description.Contains("T-shirt coton", StringComparison.Ordinal));
        ownerReceipt.Sale.Payments.ShouldContain(payment =>
            payment.PaymentMethodName == "Espèces"
            && payment.IsCash
            && payment.TenderedAr == 30_000
            && payment.ChangeAr == 5_000);
        ownerReceipt.PrinterSettings.ShouldBe(new PrinterSettings("Thermal-80", 42, 19, 858));
    }

    [Fact]
    public async Task Receipt_BR52AllowsSellerToReprintAnySaleInCurrentSessionOnly()
    {
        await using var database = new SqliteTestDatabase();
        await database.InitializeAsync();
        var ownerId = await CreateOwnerAsync(database);
        var sellerId = await CreateSellerAsync(database);
        var variantId = await CreateVariantAsync(database, ownerId, stock: 1);
        await OpenSessionAsync(database, ownerId);
        await using var context = database.CreateContext();
        var completed = await CreateHandler(context, new TestCurrentUser(Role.Owner, ownerId))
            .ExecuteAsync(CreateCommand(variantId), TestContext.Current.CancellationToken);
        completed.IsSuccess.ShouldBeTrue();

        var store = new EfReceiptStore(context, new FixedBusinessClock());
        var currentSessionSale = await store.GetAsync(
            completed.Value.Id,
            sellerId,
            isOwner: false,
            TestContext.Current.CancellationToken);
        currentSessionSale.ShouldNotBeNull();

        var sale = await context.Sales.SingleAsync(TestContext.Current.CancellationToken);
        context.CashSessions.Add(new CashSessionRecord
        {
            Id = 2,
            BusinessDate = BusinessDate,
            OpenedByUserId = ownerId,
            OpenedAtUtc = AtUtc,
            OpeningFloatAr = 0,
            ClosedAtUtc = AtUtc,
            CashCountedAr = 0,
            CashExpectedAr = 0,
            VarianceAr = 0,
            VarianceReason = string.Empty,
            FloatLeftAr = 0,
            RemittanceAr = 0,
            Status = "Closed"
        });
        sale.CashSessionId = 2;
        await context.SaveChangesAsync(TestContext.Current.CancellationToken);
        (await store.GetAsync(
            completed.Value.Id,
            sellerId,
            isOwner: false,
            TestContext.Current.CancellationToken)).ShouldBeNull();

        sale.CashSessionId = 1;
        sale.BusinessDate = BusinessDate.AddDays(-1);
        await context.SaveChangesAsync(TestContext.Current.CancellationToken);
        var previousDateSale = await store.GetAsync(
            completed.Value.Id,
            sellerId,
            isOwner: false,
            TestContext.Current.CancellationToken);

        previousDateSale.ShouldBeNull();
        (await store.GetAsync(
            completed.Value.Id,
            ownerId,
            isOwner: true,
            TestContext.Current.CancellationToken)).ShouldNotBeNull();
    }

    [Fact]
    public async Task Receipt_ReprintWritesAuditEntryEvenWhenPrintFails()
    {
        await using var database = new SqliteTestDatabase();
        await database.InitializeAsync();
        var ownerId = await CreateOwnerAsync(database);
        var variantId = await CreateVariantAsync(database, ownerId, stock: 1);
        await OpenSessionAsync(database, ownerId);
        await using var context = database.CreateContext();
        await ConfigurePrinterAsync(context);
        var user = new TestCurrentUser(Role.Owner, ownerId);
        var sale = await CreateHandler(context, user).ExecuteAsync(
            CreateCommand(variantId),
            TestContext.Current.CancellationToken);
        sale.IsSuccess.ShouldBeTrue();
        var printer = new FailedReceiptPrinter();
        var handler = new PrintSaleReceiptHandler(
            new EfReceiptStore(context, new FixedBusinessClock()),
            printer,
            new AuthorizationService(user),
            user);

        var result = await handler.ExecuteAsync(
            sale.Value.Id,
            new ReceiptLabels("Tel", "NIF", "STAT", "Ticket", "Vendeur", "Sous-total", "Remise", "TOTAL", "Rendu", "Réf"),
            TestContext.Current.CancellationToken,
            isReprint: true);

        result.IsSuccess.ShouldBeFalse();
        result.Error.Code.ShouldBe("Printer.Unavailable");
        printer.PrintCount.ShouldBe(1);
        (await context.AuditLogs.CountAsync(
            log => log.Action == "ReceiptReprinted" && log.EntityId == sale.Value.Id,
            TestContext.Current.CancellationToken)).ShouldBe(1);
    }

    [Fact]
    public async Task Receipt_PrintFailureLeavesCommittedSaleAndDecrementedStock()
    {
        await using var database = new SqliteTestDatabase();
        await database.InitializeAsync();
        var ownerId = await CreateOwnerAsync(database);
        var variantId = await CreateVariantAsync(database, ownerId, stock: 2);
        await OpenSessionAsync(database, ownerId);
        await using var context = database.CreateContext();
        await ConfigurePrinterAsync(context);
        var user = new TestCurrentUser(Role.Owner, ownerId);
        var sale = await CreateHandler(context, user).ExecuteAsync(
            CreateCommand(variantId),
            TestContext.Current.CancellationToken);
        sale.IsSuccess.ShouldBeTrue();

        var printer = new FailedReceiptPrinter
        {
            OnPrint = async () =>
            {
                await using var observer = database.CreateContext();
                (await observer.Sales.SingleOrDefaultAsync(
                    item => item.Id == sale.Value.Id,
                    TestContext.Current.CancellationToken)).ShouldNotBeNull();
                (await observer.ProductVariants.SingleAsync(
                    item => item.Id == variantId,
                    TestContext.Current.CancellationToken)).QuantityOnHand.ShouldBe(1);
            }
        };
        var printResult = await new PrintSaleReceiptHandler(
                new EfReceiptStore(context, new FixedBusinessClock()),
                printer,
                new AuthorizationService(user),
                user)
            .ExecuteAsync(
                sale.Value.Id,
                new ReceiptLabels("Tel", "NIF", "STAT", "Ticket", "Vendeur", "Sous-total", "Remise", "TOTAL", "Rendu", "Réf"),
                TestContext.Current.CancellationToken);

        printResult.IsSuccess.ShouldBeFalse();
        printer.PrintCount.ShouldBe(1);
        (await context.Sales.SingleAsync(
            item => item.Id == sale.Value.Id,
            TestContext.Current.CancellationToken)).Status.ShouldBe("Completed");
        (await context.ProductVariants.SingleAsync(
            item => item.Id == variantId,
            TestContext.Current.CancellationToken)).QuantityOnHand.ShouldBe(1);
    }

    [Fact]
    public async Task Complete_BR14PersistsWholesalePriceTierForReceiptSnapshot()
    {
        await using var database = new SqliteTestDatabase();
        await database.InitializeAsync();
        var ownerId = await CreateOwnerAsync(database);
        var variantId = await CreateVariantAsync(database, ownerId, stock: 3);
        await OpenSessionAsync(database, ownerId);
        await using var context = database.CreateContext();
        var sale = await CreateHandler(context, new TestCurrentUser(Role.Owner, ownerId))
            .ExecuteAsync(
                new CompleteSaleCommand(
                    [new SaleCartLine(variantId, 3, 0, 0)],
                    0,
                    0,
                    [new SalePayment(1, 60_000, 60_000, null)]),
                TestContext.Current.CancellationToken);

        sale.IsSuccess.ShouldBeTrue();
        var line = await context.SaleLines.SingleAsync(TestContext.Current.CancellationToken);
        line.PriceTier.ShouldBe(nameof(SalePriceTier.Wholesale));
        var receipt = await new EfReceiptStore(context, new FixedBusinessClock()).GetAsync(
            sale.Value.Id,
            ownerId,
            isOwner: true,
            TestContext.Current.CancellationToken);
        receipt.ShouldNotBeNull();
        receipt!.Sale.Lines.Single().PriceTier.ShouldBe(SalePriceTier.Wholesale);
    }

    [Fact]
    public async Task Complete_BR01RejectsSaleWithoutOpenCashSession()
    {
        await using var database = new SqliteTestDatabase();
        await database.InitializeAsync();
        var ownerId = await CreateOwnerAsync(database);
        var variantId = await CreateVariantAsync(database, ownerId, stock: 1);
        await using var context = database.CreateContext();
        var handler = CreateHandler(context, new TestCurrentUser(Role.Owner, ownerId));

        var result = await handler.ExecuteAsync(CreateCommand(variantId), TestContext.Current.CancellationToken);

        result.IsSuccess.ShouldBeFalse();
        result.Error.Code.ShouldBe("Sales.CashSession.Required");
    }

    [Fact]
    public async Task Complete_BR53RejectsSaleWhenPreviousDaySessionRemainsOpen()
    {
        await using var database = new SqliteTestDatabase();
        await database.InitializeAsync();
        var ownerId = await CreateOwnerAsync(database);
        var variantId = await CreateVariantAsync(database, ownerId, stock: 1);
        await OpenSessionAsync(database, ownerId);
        await using var context = database.CreateContext();
        var session = await context.CashSessions.SingleAsync(TestContext.Current.CancellationToken);
        session.BusinessDate = BusinessDate.AddDays(-1);
        await context.SaveChangesAsync(TestContext.Current.CancellationToken);

        var result = await CreateHandler(
                context,
                new TestCurrentUser(Role.Owner, ownerId))
            .ExecuteAsync(CreateCommand(variantId), TestContext.Current.CancellationToken);

        result.IsSuccess.ShouldBeFalse();
        result.Error.Code.ShouldBe("Sales.CashSession.Required");
        (await context.Sales.CountAsync(TestContext.Current.CancellationToken)).ShouldBe(0);
        (await context.Set<SaleRecord>().CountAsync(TestContext.Current.CancellationToken)).ShouldBe(0);
    }

    [Fact]
    public async Task Complete_BR09_10_12WritesSalePaymentTicketSnapshotsStockAndAuditAtomically()
    {
        await using var database = new SqliteTestDatabase();
        await database.InitializeAsync();
        var ownerId = await CreateOwnerAsync(database);
        var variantId = await CreateVariantAsync(database, ownerId, stock: 2);
        await OpenSessionAsync(database, ownerId);
        await using var context = database.CreateContext();
        var handler = CreateHandler(context, new TestCurrentUser(Role.Owner, ownerId));

        var result = await handler.ExecuteAsync(CreateCommand(variantId), TestContext.Current.CancellationToken);

        result.IsSuccess.ShouldBeTrue();
        result.Value.TicketNumber.ShouldBe("T-2026-000001");
        result.Value.TotalAr.ShouldBe(25_000);
        var sale = await context.Set<SaleRecord>().SingleAsync(TestContext.Current.CancellationToken);
        sale.Status.ShouldBe("Completed");
        sale.CashSessionId.ShouldBe(1);
        var line = await context.Set<SaleLineRecord>().SingleAsync(TestContext.Current.CancellationToken);
        line.UnitPriceAr.ShouldBe(25_000);
        line.SkuSnapshot.ShouldNotBeNullOrWhiteSpace();
        line.DescriptionSnapshot.ShouldContain("T-shirt coton");
        (await context.Set<PaymentRecord>().SingleAsync(TestContext.Current.CancellationToken))
            .ChangeAr.ShouldBe(5_000);
        var variant = await context.ProductVariants.SingleAsync(
            item => item.Id == variantId,
            TestContext.Current.CancellationToken);
        variant.QuantityOnHand.ShouldBe(1);
        (await context.StockMovements.SingleAsync(
            movement => movement.Type == StockMovementType.Sale,
            TestContext.Current.CancellationToken))
            .Type.ShouldBe(StockMovementType.Sale);
        (await context.AuditLogs.CountAsync(
            item => item.Action == "SaleCompleted",
            TestContext.Current.CancellationToken)).ShouldBe(1);
    }

    [Fact]
    public async Task Complete_BR09RollbackKeepsTicketAndStockWhenAuditInsertFails()
    {
        await using var database = new SqliteTestDatabase();
        await database.InitializeAsync();
        var ownerId = await CreateOwnerAsync(database);
        var variantId = await CreateVariantAsync(database, ownerId, stock: 1);
        await OpenSessionAsync(database, ownerId);
        await using (var context = database.CreateContext())
        {
            await context.Database.ExecuteSqlRawAsync(
                "CREATE TRIGGER FailSaleAudit BEFORE INSERT ON AuditLogs " +
                "WHEN NEW.Action = 'SaleCompleted' BEGIN SELECT RAISE(ABORT, 'injected'); END",
                TestContext.Current.CancellationToken);
        }

        await using var failedContext = database.CreateContext();
        var handler = CreateHandler(failedContext, new TestCurrentUser(Role.Owner, ownerId));
        await Should.ThrowAsync<DbUpdateException>(async () =>
            await handler.ExecuteAsync(CreateCommand(variantId), TestContext.Current.CancellationToken));

        failedContext.ChangeTracker.Clear();
        (await failedContext.Set<SaleRecord>().CountAsync(TestContext.Current.CancellationToken)).ShouldBe(0);
        (await failedContext.Set<SaleLineRecord>().CountAsync(TestContext.Current.CancellationToken)).ShouldBe(0);
        (await failedContext.Set<PaymentRecord>().CountAsync(TestContext.Current.CancellationToken)).ShouldBe(0);
        (await failedContext.StockMovements.CountAsync(TestContext.Current.CancellationToken)).ShouldBe(1);
        (await failedContext.ProductVariants.SingleAsync(
            item => item.Id == variantId,
            TestContext.Current.CancellationToken)).QuantityOnHand.ShouldBe(1);
        (await failedContext.NumberCounters.CountAsync(
            counter => counter.Name.StartsWith("ticket:"),
            TestContext.Current.CancellationToken)).ShouldBe(0);

        await failedContext.Database.ExecuteSqlRawAsync(
            "DROP TRIGGER FailSaleAudit",
            TestContext.Current.CancellationToken);
        var retry = await handler.ExecuteAsync(
            CreateCommand(variantId),
            TestContext.Current.CancellationToken);

        retry.IsSuccess.ShouldBeTrue();
        retry.Value.TicketNumber.ShouldBe("T-2026-000001");
        (await failedContext.ProductVariants.SingleAsync(
            item => item.Id == variantId,
            TestContext.Current.CancellationToken)).QuantityOnHand.ShouldBe(0);
    }

    [Fact]
    public async Task Complete_BR02RejectsInsufficientStockWithoutPartialWrites()
    {
        await using var database = new SqliteTestDatabase();
        await database.InitializeAsync();
        var ownerId = await CreateOwnerAsync(database);
        var variantId = await CreateVariantAsync(database, ownerId, stock: 1);
        await OpenSessionAsync(database, ownerId);
        await using var context = database.CreateContext();
        var handler = CreateHandler(context, new TestCurrentUser(Role.Owner, ownerId));

        var result = await handler.ExecuteAsync(
            CreateCommand(variantId, quantity: 2),
            TestContext.Current.CancellationToken);

        result.IsSuccess.ShouldBeFalse();
        result.Error.Code.ShouldBe("Sales.Stock.Insufficient");
        (await context.Set<SaleRecord>().CountAsync(TestContext.Current.CancellationToken)).ShouldBe(0);
        (await context.NumberCounters.CountAsync(
            counter => counter.Name.StartsWith("ticket:"),
            TestContext.Current.CancellationToken)).ShouldBe(0);
    }

    [Fact]
    public async Task Complete_BR02ConcurrentSalesOnLastUnitAllowOnlyOneSale()
    {
        await using var database = new SqliteTestDatabase();
        await database.InitializeAsync();
        var ownerId = await CreateOwnerAsync(database);
        var variantId = await CreateVariantAsync(database, ownerId, stock: 1);
        await OpenSessionAsync(database, ownerId);
        await using var firstContext = database.CreateContext();
        await using var secondContext = database.CreateContext();
        var first = CreateHandler(firstContext, new TestCurrentUser(Role.Owner, ownerId));
        var second = CreateHandler(secondContext, new TestCurrentUser(Role.Owner, ownerId));

        var outcomes = await Task.WhenAll(
            first.ExecuteAsync(CreateCommand(variantId), TestContext.Current.CancellationToken),
            second.ExecuteAsync(CreateCommand(variantId), TestContext.Current.CancellationToken));

        outcomes.Count(result => result.IsSuccess).ShouldBe(1);
        outcomes.Single(result => !result.IsSuccess).Error.Code.ShouldBe("Sales.Stock.Insufficient");
        (await firstContext.Set<SaleRecord>().CountAsync(TestContext.Current.CancellationToken)).ShouldBe(1);
        (await firstContext.ProductVariants.SingleAsync(
            item => item.Id == variantId,
            TestContext.Current.CancellationToken)).QuantityOnHand.ShouldBe(0);
    }

    [Fact]
    public async Task Complete_BR14UsesWholesalePriceForThreeUnitsAcrossVariantsOfSameProduct()
    {
        await using var database = new SqliteTestDatabase();
        await database.InitializeAsync();
        var ownerId = await CreateOwnerAsync(database);
        var variantIds = await CreateProductVariantsAsync(database, ownerId);
        await OpenSessionAsync(database, ownerId);
        await using var context = database.CreateContext();
        var handler = CreateHandler(context, new TestCurrentUser(Role.Owner, ownerId));
        var command = new CompleteSaleCommand(
            variantIds.Select(id => new SaleCartLine(id, 1, 0, 0)).ToArray(),
            0,
            0,
            [new SalePayment(1, 60_000, 60_000, null)]);

        var result = await handler.ExecuteAsync(command, TestContext.Current.CancellationToken);

        result.IsSuccess.ShouldBeTrue(
            result.IsSuccess ? null : $"{result.Error.Code}: {result.Error.Message}");
        result.Value.TotalAr.ShouldBe(60_000);
        var lines = await context.SaleLines.ToListAsync(TestContext.Current.CancellationToken);
        lines.Count.ShouldBe(3);
        lines.ShouldAllBe(line =>
            line.UnitPriceAr == 20_000 && line.PriceTier == nameof(SalePriceTier.Wholesale));
    }

    [Fact]
    public async Task Complete_BR14DoesNotGroupDifferentProductsForWholesaleThreshold()
    {
        await using var database = new SqliteTestDatabase();
        await database.InitializeAsync();
        var ownerId = await CreateOwnerAsync(database);
        var firstVariantId = await CreateVariantAsync(database, ownerId, stock: 2);
        var secondVariantId = await CreateVariantAsync(database, ownerId, stock: 2);
        await OpenSessionAsync(database, ownerId);
        await using var context = database.CreateContext();
        var handler = CreateHandler(context, new TestCurrentUser(Role.Owner, ownerId));
        var command = new CompleteSaleCommand(
            [
                new SaleCartLine(firstVariantId, 2, 0, 0),
                new SaleCartLine(secondVariantId, 2, 0, 0)
            ],
            0,
            0,
            [new SalePayment(1, 100_000, 100_000, null)]);

        var result = await handler.ExecuteAsync(command, TestContext.Current.CancellationToken);

        result.IsSuccess.ShouldBeTrue(
            result.IsSuccess ? null : $"{result.Error.Code}: {result.Error.Message}");
        result.Value.TotalAr.ShouldBe(100_000);
        var lines = await context.SaleLines
            .OrderBy(line => line.VariantId)
            .ToListAsync(TestContext.Current.CancellationToken);
        lines.Count.ShouldBe(2);
        lines.ShouldAllBe(line =>
            line.UnitPriceAr == 25_000 && line.PriceTier == nameof(SalePriceTier.Retail));
    }

    [Fact]
    public async Task Cancel_BR32_34RestoresStockAppendsMovementsAndRecordsNegativeCashRefund()
    {
        await using var database = new SqliteTestDatabase();
        await database.InitializeAsync();
        var ownerId = await CreateOwnerAsync(database);
        var variantId = await CreateVariantAsync(database, ownerId, stock: 1);
        await OpenSessionAsync(database, ownerId);
        await using var context = database.CreateContext();
        var user = new TestCurrentUser(Role.Owner, ownerId);
        var sale = await CreateHandler(context, user).ExecuteAsync(
            CreateCommand(variantId),
            TestContext.Current.CancellationToken);
        sale.IsSuccess.ShouldBeTrue();
        var handler = new CancelSaleHandler(
            new EfSalesStore(context, new EfNumberSequence(context)),
            new AuthorizationService(user),
            user,
            new FixedBusinessClock());
        var command = new SaleCancellationCommand(sale.Value.Id, "Erreur de caisse", 1);

        var result = await handler.ExecuteAsync(command, TestContext.Current.CancellationToken);
        var secondResult = await handler.ExecuteAsync(command, TestContext.Current.CancellationToken);

        result.IsSuccess.ShouldBeTrue();
        secondResult.IsSuccess.ShouldBeFalse();
        secondResult.Error.Code.ShouldBe("Sales.Cancellation.AlreadyCancelled");
        (await context.Sales.SingleAsync(TestContext.Current.CancellationToken)).Status.ShouldBe("Cancelled");
        (await context.ProductVariants.SingleAsync(
            item => item.Id == variantId,
            TestContext.Current.CancellationToken)).QuantityOnHand.ShouldBe(1);
        (await context.StockMovements.CountAsync(TestContext.Current.CancellationToken)).ShouldBe(3);
        var cashRefund = await context.CashMovements.SingleAsync(TestContext.Current.CancellationToken);
        cashRefund.Type.ShouldBe("Refund");
        cashRefund.AmountAr.ShouldBe(-25_000);
        cashRefund.ReferenceSaleId.ShouldBe(sale.Value.Id);
        var cashStore = new EfCashSessionStore(context);
        var journal = await cashStore.GetCurrentJournalAsync(
            new FixedBusinessClock().Today,
            TestContext.Current.CancellationToken);
        journal.ShouldNotBeNull();
        journal!.CancelledCashSalesAr.ShouldBe(25_000);
        journal.ExpectedCashAr.ShouldBe(0);
        var closeSnapshot = await cashStore.GetCloseSnapshotAsync(TestContext.Current.CancellationToken);
        closeSnapshot.ShouldNotBeNull();
        var closeDue = CashDueCalculator.Calculate(
            closeSnapshot!.OpeningFloatAr,
            closeSnapshot.Payments,
            closeSnapshot.CashMovementsAr,
            0,
            0);
        closeDue.ExpectedCashAr.ShouldBe(0);
        (await context.AuditLogs.CountAsync(
            item => item.Action == "SaleCancelled",
            TestContext.Current.CancellationToken)).ShouldBe(1);
        var cancelledReceipt = await new EfReceiptStore(context, new FixedBusinessClock()).GetAsync(
            sale.Value.Id,
            ownerId,
            isOwner: true,
            TestContext.Current.CancellationToken);
        cancelledReceipt.ShouldNotBeNull();
        cancelledReceipt!.Sale.IsCancelled.ShouldBeTrue();
    }

    [Fact]
    public async Task Cancel_BR35RecordsCashRefundInCurrentSessionAfterOriginSessionClosed()
    {
        await using var database = new SqliteTestDatabase();
        await database.InitializeAsync();
        var ownerId = await CreateOwnerAsync(database);
        var variantId = await CreateVariantAsync(database, ownerId, stock: 1);
        await OpenSessionAsync(database, ownerId);
        await using var context = database.CreateContext();
        var user = new TestCurrentUser(Role.Owner, ownerId);
        var sale = await CreateHandler(context, user).ExecuteAsync(
            CreateCommand(variantId),
            TestContext.Current.CancellationToken);
        sale.IsSuccess.ShouldBeTrue();

        var originSession = await context.CashSessions.SingleAsync(TestContext.Current.CancellationToken);
        var closeOutcome = await new EfCashSessionStore(context).CloseAsync(
            25_000,
            0,
            string.Empty,
            ownerId,
            AtUtc,
            TestContext.Current.CancellationToken);
        closeOutcome.Outcome.ShouldBe(CashSessionCloseOutcome.Succeeded);
        var currentDate = BusinessDate.AddDays(1);
        var openOutcome = await new EfCashSessionStore(context).OpenAsync(
            0,
            ownerId,
            AtUtc.AddDays(1),
            currentDate,
            TestContext.Current.CancellationToken);
        openOutcome.ShouldBe(CashSessionOpenOutcome.Succeeded);
        var currentSession = await context.CashSessions.SingleAsync(
            session => session.Status == "Open",
            TestContext.Current.CancellationToken);

        var handler = new CancelSaleHandler(
            new EfSalesStore(context, new EfNumberSequence(context)),
            new AuthorizationService(user),
            user,
            new FixedBusinessClock(currentDate));
        var result = await handler.ExecuteAsync(
            new SaleCancellationCommand(sale.Value.Id, "Retour de marchandise", 1),
            TestContext.Current.CancellationToken);

        result.IsSuccess.ShouldBeTrue();
        var cashRefund = await context.CashMovements.SingleAsync(TestContext.Current.CancellationToken);
        cashRefund.CashSessionId.ShouldBe(currentSession.Id);
        cashRefund.CashSessionId.ShouldNotBe(originSession.Id);
        cashRefund.ReferenceSaleId.ShouldBe(sale.Value.Id);
        cashRefund.AmountAr.ShouldBe(-25_000);
        (await context.Sales.SingleAsync(TestContext.Current.CancellationToken)).CashSessionId
            .ShouldBe(originSession.Id);
    }

    [Fact]
    public async Task Resume_BR13RejectsDisabledVariantAndKeepsCartHeld()
    {
        await using var database = new SqliteTestDatabase();
        await database.InitializeAsync();
        var ownerId = await CreateOwnerAsync(database);
        var variantId = await CreateVariantAsync(database, ownerId, stock: 1);
        await OpenSessionAsync(database, ownerId);
        await using var context = database.CreateContext();
        (await new EfCatalogStore(context).DeactivateVariantAsync(
            variantId,
            ownerId,
            AtUtc,
            TestContext.Current.CancellationToken)).ShouldBe(CatalogLifecycleOutcome.Succeeded);
        var heldCarts = CreateHeldCartStore(variantId, quantity: 1);
        var heldCartId = heldCarts.List().Single().Id;
        var user = new TestCurrentUser(Role.Owner, ownerId);
        var handler = new ResumeHeldCartHandler(
            heldCarts,
            new EfSalesStore(context, new EfNumberSequence(context)),
            new AuthorizationService(user),
            new FixedBusinessClock());

        var result = await handler.ExecuteAsync(heldCartId, TestContext.Current.CancellationToken);

        result.IsSuccess.ShouldBeFalse();
        result.Error.Code.ShouldBe("Sales.HoldCart.ReferenceUnavailable");
        heldCarts.List().Count.ShouldBe(1);
    }

    [Fact]
    public async Task Resume_BR13RechecksStockAfterAnotherSale()
    {
        await using var database = new SqliteTestDatabase();
        await database.InitializeAsync();
        var ownerId = await CreateOwnerAsync(database);
        var variantId = await CreateVariantAsync(database, ownerId, stock: 1);
        await OpenSessionAsync(database, ownerId);
        await using var context = database.CreateContext();
        var heldCarts = CreateHeldCartStore(variantId, quantity: 1);
        var heldCartId = heldCarts.List().Single().Id;
        var user = new TestCurrentUser(Role.Owner, ownerId);
        var sale = await CreateHandler(context, user).ExecuteAsync(
            CreateCommand(variantId),
            TestContext.Current.CancellationToken);
        sale.IsSuccess.ShouldBeTrue();
        var handler = new ResumeHeldCartHandler(
            heldCarts,
            new EfSalesStore(context, new EfNumberSequence(context)),
            new AuthorizationService(user),
            new FixedBusinessClock());

        var result = await handler.ExecuteAsync(heldCartId, TestContext.Current.CancellationToken);

        result.IsSuccess.ShouldBeFalse();
        result.Error.Code.ShouldBe("Sales.HoldCart.ReferenceUnavailable");
        heldCarts.List().Count.ShouldBe(1);
    }

    [Fact]
    public async Task History_BR30ReturnsSnapshotDetailsAndHonorsTicketDateAndSellerFilters()
    {
        await using var database = new SqliteTestDatabase();
        await database.InitializeAsync();
        var ownerId = await CreateOwnerAsync(database);
        var variantId = await CreateVariantAsync(database, ownerId, stock: 1);
        await OpenSessionAsync(database, ownerId);
        await using var context = database.CreateContext();
        var user = new TestCurrentUser(Role.Owner, ownerId);
        var completed = await CreateHandler(context, user).ExecuteAsync(
            CreateCommand(variantId),
            TestContext.Current.CancellationToken);
        completed.IsSuccess.ShouldBeTrue();
        var handler = new SalesHistoryHandler(
            new EfSalesStore(context, new EfNumberSequence(context)),
            new AuthorizationService(user));

        var page = await handler.ListAsync(
            new SalesHistoryQuery("T-2026-000001", BusinessDate, BusinessDate, ownerId, 0, 25),
            TestContext.Current.CancellationToken);
        var detail = await handler.GetDetailAsync(
            completed.Value.Id,
            TestContext.Current.CancellationToken);

        page.IsSuccess.ShouldBeTrue();
        page.Value.TotalCount.ShouldBe(1);
        page.Value.Items[0].TicketNumber.ShouldBe("T-2026-000001");
        detail.IsSuccess.ShouldBeTrue();
        detail.Value.Lines[0].DescriptionSnapshot.ShouldContain("T-shirt coton");
        detail.Value.Lines[0].SkuSnapshot.ShouldNotBeNullOrWhiteSpace();
        detail.Value.Lines[0].UnitPriceAr.ShouldBe(25_000);
        detail.Value.Payments[0].ChangeAr.ShouldBe(5_000);
    }

    [Fact]
    public async Task SalesPerformance_UsesOnlyCompletedSalesWithinBothInclusivePeriods()
    {
        await using var database = new SqliteTestDatabase();
        await database.InitializeAsync();
        var ownerId = await CreateOwnerAsync(database);
        await OpenSessionAsync(database, ownerId);
        await using var context = database.CreateContext();
        var sessionId = await context.CashSessions
            .Select(session => session.Id)
            .SingleAsync(TestContext.Current.CancellationToken);
        var sales = new[]
        {
            CreateCashSale(sessionId, ownerId, "T-CURRENT-START", 100_000),
            CreateCashSale(sessionId, ownerId, "T-CURRENT-END", 200_000),
            CreateCashSale(sessionId, ownerId, "T-PREVIOUS-START", 50_000),
            CreateCashSale(sessionId, ownerId, "T-CANCELLED", 900_000),
            CreateCashSale(sessionId, ownerId, "T-OUTSIDE", 500_000)
        };
        sales[0].BusinessDate = new DateOnly(2026, 11, 5);
        sales[1].BusinessDate = new DateOnly(2026, 11, 6);
        sales[2].BusinessDate = new DateOnly(2026, 11, 3);
        sales[3].BusinessDate = new DateOnly(2026, 11, 5);
        sales[3].Status = "Cancelled";
        sales[4].BusinessDate = new DateOnly(2026, 11, 2);
        context.Sales.AddRange(sales);
        await context.SaveChangesAsync(TestContext.Current.CancellationToken);
        var store = new EfSalesReportStore(context);
        var current = new ReportingDateRange(
            new DateOnly(2026, 11, 5),
            new DateOnly(2026, 11, 6));
        var previous = new ReportingDateRange(
            new DateOnly(2026, 11, 3),
            new DateOnly(2026, 11, 4));

        var result = await store.GetCompletedSalesTotalsAsync(
            current,
            previous,
            TestContext.Current.CancellationToken);

        result.Current.ShouldBe(new SalesPeriodTotals(300_000, 2));
        result.Previous.ShouldBe(new SalesPeriodTotals(50_000, 1));
    }

    [Fact]
    public async Task TopSellingProducts_RanksCompletedSalesAndAppliesPeriodCategoryGenderAndVariantFilters()
    {
        await using var database = new SqliteTestDatabase();
        await database.InitializeAsync();
        var ownerId = await CreateOwnerAsync(database);
        await OpenSessionAsync(database, ownerId);
        await using var context = database.CreateContext();
        var catalog = new EfCatalogStore(context);
        var firstProductResult = await catalog.CreateProductAsync(
            new CreateProductCommand(
                "T-shirt coton",
                null,
                1,
                ProductGender.Unisex,
                25_000,
                12_000,
                [
                    new ProductVariantRequest(1, 1, null),
                    new ProductVariantRequest(2, 2, null)
                ]),
            ownerId,
            AtUtc,
            TestContext.Current.CancellationToken);
        var secondProductResult = await catalog.CreateProductAsync(
            new CreateProductCommand(
                "Chemise",
                null,
                2,
                ProductGender.Women,
                40_000,
                20_000,
                [new ProductVariantRequest(1, 1, null)]),
            ownerId,
            AtUtc,
            TestContext.Current.CancellationToken);
        firstProductResult.Outcome.ShouldBe(CatalogSaveOutcome.Succeeded);
        secondProductResult.Outcome.ShouldBe(CatalogSaveOutcome.Succeeded);

        var firstProductVariants = await context.ProductVariants
            .Where(variant => variant.ProductId == firstProductResult.Product!.Id)
            .OrderBy(variant => variant.SizeId)
            .Select(variant => new
            {
                variant.Id,
                Sku = variant.Sku.Value
            })
            .ToArrayAsync(TestContext.Current.CancellationToken);
        var secondProductVariant = await context.ProductVariants
            .Where(variant => variant.ProductId == secondProductResult.Product!.Id)
            .Select(variant => new
            {
                variant.Id,
                Sku = variant.Sku.Value
            })
            .SingleAsync(TestContext.Current.CancellationToken);
        var sessionId = await context.CashSessions
            .Select(session => session.Id)
            .SingleAsync(TestContext.Current.CancellationToken);
        var currentSales = new[]
        {
            CreateCashSale(sessionId, ownerId, "T-RANK-1", 40_000),
            CreateCashSale(sessionId, ownerId, "T-RANK-2", 20_000),
            CreateCashSale(sessionId, ownerId, "T-RANK-3", 80_000),
            CreateCashSale(sessionId, ownerId, "T-RANK-CANCELLED", 900_000),
            CreateCashSale(sessionId, ownerId, "T-RANK-OUTSIDE", 700_000)
        };
        currentSales[0].BusinessDate = new DateOnly(2026, 11, 5);
        currentSales[3].BusinessDate = new DateOnly(2026, 11, 6);
        currentSales[3].Status = "Cancelled";
        currentSales[4].BusinessDate = new DateOnly(2026, 11, 4);
        context.Sales.AddRange(currentSales);
        await context.SaveChangesAsync(TestContext.Current.CancellationToken);
        context.SaleLines.AddRange(
            new SaleLineRecord
            {
                SaleId = currentSales[0].Id,
                VariantId = firstProductVariants[0].Id,
                SkuSnapshot = firstProductVariants[0].Sku,
                DescriptionSnapshot = "T-shirt coton · Noir · XS",
                Quantity = 2,
                UnitPriceAr = 20_000,
                PriceTier = "Retail",
                LineDiscountAr = 0,
                LineTotalAr = 40_000
            },
            new SaleLineRecord
            {
                SaleId = currentSales[1].Id,
                VariantId = firstProductVariants[1].Id,
                SkuSnapshot = firstProductVariants[1].Sku,
                DescriptionSnapshot = "T-shirt coton · Blanc · S",
                Quantity = 1,
                UnitPriceAr = 20_000,
                PriceTier = "Retail",
                LineDiscountAr = 0,
                LineTotalAr = 20_000
            },
            new SaleLineRecord
            {
                SaleId = currentSales[2].Id,
                VariantId = secondProductVariant.Id,
                SkuSnapshot = secondProductVariant.Sku,
                DescriptionSnapshot = "Chemise · Noir · XS",
                Quantity = 2,
                UnitPriceAr = 40_000,
                PriceTier = "Retail",
                LineDiscountAr = 0,
                LineTotalAr = 80_000
            },
            new SaleLineRecord
            {
                SaleId = currentSales[3].Id,
                VariantId = secondProductVariant.Id,
                SkuSnapshot = secondProductVariant.Sku,
                DescriptionSnapshot = "Chemise annulée",
                Quantity = 50,
                UnitPriceAr = 18_000,
                PriceTier = "Retail",
                LineDiscountAr = 0,
                LineTotalAr = 900_000
            },
            new SaleLineRecord
            {
                SaleId = currentSales[4].Id,
                VariantId = secondProductVariant.Id,
                SkuSnapshot = secondProductVariant.Sku,
                DescriptionSnapshot = "Chemise hors période",
                Quantity = 40,
                UnitPriceAr = 17_500,
                PriceTier = "Retail",
                LineDiscountAr = 0,
                LineTotalAr = 700_000
            });
        await context.SaveChangesAsync(TestContext.Current.CancellationToken);
        var store = new EfSalesReportStore(context);
        var period = new ReportingDateRange(
            new DateOnly(2026, 11, 5),
            new DateOnly(2026, 11, 6));
        var categories = await store.GetSalesReportCategoriesAsync(
            TestContext.Current.CancellationToken);

        var byQuantity = await store.GetTopSellingProductsAsync(
            new TopSellingProductsQuery(
                period,
                null,
                null,
                GroupByVariant: false,
                TopSellingProductsSort.Quantity),
            TestContext.Current.CancellationToken);
        var byRevenue = await store.GetTopSellingProductsAsync(
            new TopSellingProductsQuery(
                period,
                null,
                null,
                GroupByVariant: false,
                TopSellingProductsSort.Revenue),
            TestContext.Current.CancellationToken);
        var byCategoryAndGender = await store.GetTopSellingProductsAsync(
            new TopSellingProductsQuery(
                period,
                2,
                ProductGender.Women,
                GroupByVariant: false,
                TopSellingProductsSort.Quantity),
            TestContext.Current.CancellationToken);
        var byVariant = await store.GetTopSellingProductsAsync(
            new TopSellingProductsQuery(
                period,
                1,
                ProductGender.Unisex,
                GroupByVariant: true,
                TopSellingProductsSort.Quantity),
            TestContext.Current.CancellationToken);

        categories.ShouldContain(new SalesReportCategory(1, "T-shirts"));
        categories.ShouldContain(new SalesReportCategory(2, "Chemises"));
        byQuantity.Select(product => product.ProductName).ShouldBe(["T-shirt coton", "Chemise"]);
        byQuantity.Select(product => product.Quantity).ShouldBe([3, 2]);
        byQuantity.Select(product => product.RevenueAr).ShouldBe([60_000, 80_000]);
        byRevenue[0].ProductName.ShouldBe("Chemise");
        byCategoryAndGender.Select(product => product.ProductName).ShouldBe(["Chemise"]);
        byVariant.Count.ShouldBe(2);
        byVariant.Sum(product => product.Quantity).ShouldBe(3);
        byVariant.Select(product => product.VariantName).ShouldContain("Noir · XS");
        byVariant.Select(product => product.VariantName).ShouldContain("Blanc · S");
    }

    [Fact]
    public async Task SalesAnalysis_ApportionsGlobalDiscountAndFindsDeadStockAtBoundary()
    {
        await using var database = new SqliteTestDatabase();
        await database.InitializeAsync();
        var ownerId = await CreateOwnerAsync(database);
        var sellerId = await CreateSellerAsync(database);
        var asOfDate = new DateOnly(2026, 11, 6);
        var cutoff = asOfDate.AddDays(-60);
        await using var context = database.CreateContext();
        await OpenSessionAsync(database, ownerId);
        var categoryVariant = await CreateReportingVariantAsync(
            context, ownerId, "T-shirt marge", 1, 50);
        var otherCategoryVariant = await CreateReportingVariantAsync(
            context, ownerId, "Chemise sans coût", 2, null);
        var neverSoldVariant = await CreateReportingVariantAsync(
            context, ownerId, "Jamais vendu", 1, 50);
        var oldSaleVariant = await CreateReportingVariantAsync(
            context, ownerId, "Vente ancienne", 1, 50);
        var recentSaleVariant = await CreateReportingVariantAsync(
            context, ownerId, "Vente récente", 1, 50);

        var currentSale = new SaleRecord
        {
            TicketNumber = "T-2026-900001",
            CashSessionId = 1,
            SoldByUserId = sellerId,
            CreatedAtUtc = AtUtc,
            BusinessDate = BusinessDate,
            SubtotalAr = 300,
            DiscountAr = 20,
            TotalAr = 280,
            Status = "Completed"
        };
        var oldSale = new SaleRecord
        {
            TicketNumber = "T-2026-900002",
            CashSessionId = 1,
            SoldByUserId = sellerId,
            CreatedAtUtc = AtUtc.AddDays(-60),
            BusinessDate = cutoff,
            SubtotalAr = 20,
            DiscountAr = 0,
            TotalAr = 20,
            Status = "Completed"
        };
        var recentSale = new SaleRecord
        {
            TicketNumber = "T-2026-900003",
            CashSessionId = 1,
            SoldByUserId = sellerId,
            CreatedAtUtc = AtUtc.AddDays(-59),
            BusinessDate = cutoff.AddDays(1),
            SubtotalAr = 30,
            DiscountAr = 0,
            TotalAr = 30,
            Status = "Completed"
        };
        context.Sales.AddRange(currentSale, oldSale, recentSale);
        await context.SaveChangesAsync(TestContext.Current.CancellationToken);
        context.SaleLines.AddRange(
            new SaleLineRecord
            {
                SaleId = currentSale.Id,
                VariantId = categoryVariant,
                SkuSnapshot = "TST-0001-NOI-XS",
                DescriptionSnapshot = "T-shirt marge",
                Quantity = 2,
                UnitPriceAr = 100,
                PriceTier = "Retail",
                LineDiscountAr = 10,
                LineTotalAr = 190,
                UnitCostSnapshotAr = 50
            },
            new SaleLineRecord
            {
                SaleId = currentSale.Id,
                VariantId = otherCategoryVariant,
                SkuSnapshot = "TST-0002-NOI-XS",
                DescriptionSnapshot = "Chemise sans coût",
                Quantity = 1,
                UnitPriceAr = 100,
                PriceTier = "Retail",
                LineDiscountAr = 0,
                LineTotalAr = 100,
                UnitCostSnapshotAr = null
            },
            new SaleLineRecord
            {
                SaleId = oldSale.Id,
                VariantId = oldSaleVariant,
                SkuSnapshot = "TST-0004-NOI-XS",
                DescriptionSnapshot = "Vente ancienne",
                Quantity = 1,
                UnitPriceAr = 20,
                PriceTier = "Retail",
                LineDiscountAr = 0,
                LineTotalAr = 20,
                UnitCostSnapshotAr = 10
            },
            new SaleLineRecord
            {
                SaleId = recentSale.Id,
                VariantId = recentSaleVariant,
                SkuSnapshot = "TST-0005-NOI-XS",
                DescriptionSnapshot = "Vente récente",
                Quantity = 1,
                UnitPriceAr = 30,
                PriceTier = "Retail",
                LineDiscountAr = 0,
                LineTotalAr = 30,
                UnitCostSnapshotAr = 10
            });
        var cashMethodId = await context.PaymentMethods
            .Where(method => method.Code == "CASH")
            .Select(method => method.Id)
            .SingleAsync(TestContext.Current.CancellationToken);
        var mobileMethodId = await context.PaymentMethods
            .Where(method => method.Code == "MVOLA")
            .Select(method => method.Id)
            .SingleAsync(TestContext.Current.CancellationToken);
        context.Payments.AddRange(
            new PaymentRecord
            {
                SaleId = currentSale.Id,
                PaymentMethodId = cashMethodId,
                AmountAr = 200,
                ChangeAr = 0
            },
            new PaymentRecord
            {
                SaleId = currentSale.Id,
                PaymentMethodId = mobileMethodId,
                AmountAr = 80,
                ChangeAr = 0
            });
        await context.SaveChangesAsync(TestContext.Current.CancellationToken);
        var store = new EfSalesReportStore(context);

        var report = await store.GetSalesAnalysisAsync(
            new SalesAnalysisQuery(
                new ReportingDateRange(BusinessDate, BusinessDate),
                asOfDate,
                60),
            TestContext.Current.CancellationToken);

        report.ByCategory.Select(item => item.RevenueAr).ShouldBe([183, 97]);
        report.ByCategory.Sum(item => item.RevenueAr).ShouldBe(currentSale.TotalAr);
        report.BySeller.ShouldContain(item =>
            item.Name == "Vendeur"
            && item.SaleCount == 1
            && item.Quantity == 3
            && item.RevenueAr == currentSale.TotalAr);
        report.ByPaymentMethod.Sum(item => item.AmountAr).ShouldBe(currentSale.TotalAr);
        report.ByPaymentMethod.Select(item => item.PaymentMethodName).ShouldContain("MVola");
        report.GrossMargin.ShouldBe(new GrossMarginSummary(83, 1, 2, 1, 1));
        report.DeadStock.Select(item => item.ProductName)
            .ShouldContain("Jamais vendu");
        report.DeadStock.Select(item => item.ProductName)
            .ShouldContain("Vente ancienne");
        report.DeadStock.Select(item => item.ProductName)
            .ShouldNotContain("Vente récente");
    }

    [Fact]
    public async Task OpenSession_BR50CreatesOnlyOneOpenSessionAndAuditsOpeningFloat()
    {
        await using var database = new SqliteTestDatabase();
        await database.InitializeAsync();
        var ownerId = await CreateOwnerAsync(database);
        await using var context = database.CreateContext();
        var store = new EfCashSessionStore(context);

        var first = await store.OpenAsync(
            10_000, ownerId, AtUtc, BusinessDate, TestContext.Current.CancellationToken);
        var second = await store.OpenAsync(
            5_000, ownerId, AtUtc, BusinessDate, TestContext.Current.CancellationToken);

        first.ShouldBe(CashSessionOpenOutcome.Succeeded);
        second.ShouldBe(CashSessionOpenOutcome.AlreadyOpen);
        (await context.CashSessions.CountAsync(TestContext.Current.CancellationToken)).ShouldBe(1);
        (await context.CashSessions.SingleAsync(TestContext.Current.CancellationToken))
            .OpeningFloatAr.ShouldBe(10_000);
        (await context.AuditLogs.CountAsync(
            item => item.Action == "CashSessionOpened",
            TestContext.Current.CancellationToken)).ShouldBe(1);
    }

    [Fact]
    public async Task OpenSession_BR53RequiresPreviousDaySessionClosureBeforeOpeningToday()
    {
        await using var database = new SqliteTestDatabase();
        await database.InitializeAsync();
        var ownerId = await CreateOwnerAsync(database);
        await using var context = database.CreateContext();
        var store = new EfCashSessionStore(context);
        var yesterday = BusinessDate.AddDays(-1);
        await store.OpenAsync(
            0, ownerId, AtUtc.AddDays(-1), yesterday, TestContext.Current.CancellationToken);

        var state = await store.GetSessionStatusAsync(
            BusinessDate,
            TestContext.Current.CancellationToken);
        var result = await store.OpenAsync(
            0, ownerId, AtUtc, BusinessDate, TestContext.Current.CancellationToken);

        state.RequiresPreviousSessionClosure.ShouldBeTrue();
        state.IsOpenForBusinessDate.ShouldBeFalse();
        state.OpenSessionBusinessDate.ShouldBe(yesterday);
        state.OpenedAtUtc.ShouldBe(AtUtc.AddDays(-1));
        state.OpeningFloatAr.ShouldBe(0);
        result.ShouldBe(CashSessionOpenOutcome.PreviousSessionRequiresClosure);
        (await context.CashSessions.CountAsync(TestContext.Current.CancellationToken)).ShouldBe(1);
    }

    [Fact]
    public async Task CurrentJournal_BR52ReturnsOnlyOpenCurrentSessionWithRunningCashAndOtherModes()
    {
        await using var database = new SqliteTestDatabase();
        await database.InitializeAsync();
        var ownerId = await CreateOwnerAsync(database);
        await using var context = database.CreateContext();
        var store = new EfCashSessionStore(context);
        await store.OpenAsync(
            20_000, ownerId, AtUtc, BusinessDate, TestContext.Current.CancellationToken);
        var session = await context.CashSessions.SingleAsync(TestContext.Current.CancellationToken);
        var sales = new[]
        {
            CreateCashSale(session.Id, ownerId, "T-1", 50_000),
            CreateCashSale(session.Id, ownerId, "T-2", 25_000),
            CreateCashSale(session.Id, ownerId, "T-3", 40_000)
        };
        sales[1].CreatedAtUtc = AtUtc.AddHours(1);
        sales[2].CreatedAtUtc = AtUtc.AddHours(2);
        sales[2].Status = "Cancelled";
        context.Sales.AddRange(sales);
        await context.SaveChangesAsync(TestContext.Current.CancellationToken);
        var saleIds = await context.Sales.ToDictionaryAsync(
            sale => sale.TicketNumber,
            sale => sale.Id,
            TestContext.Current.CancellationToken);
        context.Payments.AddRange(
            new PaymentRecord { SaleId = saleIds["T-1"], PaymentMethodId = 1, AmountAr = 50_000 },
            new PaymentRecord { SaleId = saleIds["T-2"], PaymentMethodId = 1, AmountAr = 15_000 },
            new PaymentRecord { SaleId = saleIds["T-2"], PaymentMethodId = 3, AmountAr = 10_000 },
            new PaymentRecord { SaleId = saleIds["T-3"], PaymentMethodId = 1, AmountAr = 40_000 });
        context.CashMovements.AddRange(
            new CashMovementRecord
            {
                CashSessionId = session.Id,
                Type = "Expense",
                AmountAr = -3_000,
                Reason = "Transport",
                UserId = ownerId,
                CreatedAtUtc = AtUtc
            },
            new CashMovementRecord
            {
                CashSessionId = session.Id,
                Type = "Refund",
                AmountAr = -40_000,
                Reason = "Annulation",
                UserId = ownerId,
                CreatedAtUtc = AtUtc.AddHours(2),
                ReferenceSaleId = saleIds["T-3"]
            });
        await context.SaveChangesAsync(TestContext.Current.CancellationToken);

        var journal = await store.GetCurrentJournalAsync(
            BusinessDate,
            TestContext.Current.CancellationToken);

        journal.ShouldNotBeNull();
        journal.CompletedSalesCount.ShouldBe(2);
        journal.CancelledSalesCount.ShouldBe(1);
        journal.CompletedSalesTotalAr.ShouldBe(75_000);
        journal.CashSalesAr.ShouldBe(65_000);
        journal.OtherPaymentsTotalAr.ShouldBe(10_000);
        journal.OtherPaymentsAr["Orange Money"].ShouldBe(10_000);
        journal.CashMovementsAr.ShouldBe(-43_000);
        journal.ExpectedCashAr.ShouldBe(42_000);
        journal.Sales.Select(item => item.TicketNumber).ShouldBe(["T-1", "T-2", "T-3"]);
        journal.Sales.Select(item => item.SaleId).ShouldBe([
            saleIds["T-1"], saleIds["T-2"], saleIds["T-3"]]);
        journal.Sales[1].CumulativeCashSalesAr.ShouldBe(65_000);
        journal.Sales[2].CashSalesAr.ShouldBe(0);
        journal.Sales[2].CumulativeCashSalesAr.ShouldBe(65_000);
    }

    [Fact]
    public async Task CurrentJournal_BR52DoesNotExposePreviousDayOpenSession()
    {
        await using var database = new SqliteTestDatabase();
        await database.InitializeAsync();
        var ownerId = await CreateOwnerAsync(database);
        await using var context = database.CreateContext();
        var store = new EfCashSessionStore(context);
        await store.OpenAsync(
            0,
            ownerId,
            AtUtc.AddDays(-1),
            BusinessDate.AddDays(-1),
            TestContext.Current.CancellationToken);

        var journal = await store.GetCurrentJournalAsync(
            BusinessDate,
            TestContext.Current.CancellationToken);

        journal.ShouldBeNull();
    }

    [Theory]
    [InlineData(CashMovementType.Expense, -3_000)]
    [InlineData(CashMovementType.Withdrawal, -3_000)]
    [InlineData(CashMovementType.Deposit, 3_000)]
    public async Task RecordCashMovement_BR58PersistsSignedMovementAndAudit(
        CashMovementType type,
        long expectedAmountAr)
    {
        await using var database = new SqliteTestDatabase();
        await database.InitializeAsync();
        var ownerId = await CreateOwnerAsync(database);
        await using var context = database.CreateContext();
        var store = new EfCashSessionStore(context);
        await store.OpenAsync(
            20_000, ownerId, AtUtc, BusinessDate, TestContext.Current.CancellationToken);

        var result = await store.RecordMovementAsync(
            type,
            3_000,
            "Transport",
            ownerId,
            AtUtc.AddMinutes(5),
            TestContext.Current.CancellationToken);

        result.ShouldBe(CashMovementRecordOutcome.Succeeded);
        var movement = await context.CashMovements.SingleAsync(TestContext.Current.CancellationToken);
        movement.Type.ShouldBe(type.ToString());
        movement.AmountAr.ShouldBe(expectedAmountAr);
        movement.Reason.ShouldBe("Transport");
        movement.UserId.ShouldBe(ownerId);
        movement.CreatedAtUtc.ShouldBe(AtUtc.AddMinutes(5));
        (await context.AuditLogs.CountAsync(
            item => item.Action == "CashMovementRecorded",
            TestContext.Current.CancellationToken)).ShouldBe(1);
        var journal = await store.GetCurrentJournalAsync(
            BusinessDate,
            TestContext.Current.CancellationToken);
        journal!.CashMovementsAr.ShouldBe(expectedAmountAr);
        journal.ExpectedCashAr.ShouldBe(20_000 + expectedAmountAr);
    }

    [Fact]
    public async Task RecordCashMovement_BR58RejectsClosedSession()
    {
        await using var database = new SqliteTestDatabase();
        await database.InitializeAsync();
        var ownerId = await CreateOwnerAsync(database);
        await using var context = database.CreateContext();
        var store = new EfCashSessionStore(context);
        await store.OpenAsync(
            20_000, ownerId, AtUtc, BusinessDate, TestContext.Current.CancellationToken);
        await store.CloseAsync(
            20_000,
            20_000,
            string.Empty,
            ownerId,
            AtUtc.AddHours(1),
            TestContext.Current.CancellationToken);

        var result = await store.RecordMovementAsync(
            CashMovementType.Deposit,
            5_000,
            "Apport caisse",
            ownerId,
            AtUtc.AddHours(2),
            TestContext.Current.CancellationToken);

        result.ShouldBe(CashMovementRecordOutcome.NoOpenSession);
        (await context.CashMovements.CountAsync(TestContext.Current.CancellationToken)).ShouldBe(0);
    }

    [Fact]
    public async Task CloseSession_BR54To56CalculatesAndPersistsImmutableRemittance()
    {
        await using var database = new SqliteTestDatabase();
        await database.InitializeAsync();
        var ownerId = await CreateOwnerAsync(database);
        await using var context = database.CreateContext();
        var store = new EfCashSessionStore(context);
        await store.OpenAsync(
            20_000, ownerId, AtUtc, BusinessDate, TestContext.Current.CancellationToken);
        var session = await context.CashSessions.SingleAsync(TestContext.Current.CancellationToken);
        context.Sales.AddRange(
            CreateCashSale(session.Id, ownerId, "T-1", 50_000),
            CreateCashSale(session.Id, ownerId, "T-2", 30_000),
            CreateCashSale(session.Id, ownerId, "T-3", 25_000),
            CreateCashSale(session.Id, ownerId, "T-4", 25_000));
        await context.SaveChangesAsync(TestContext.Current.CancellationToken);
        var sales = await context.Sales.ToDictionaryAsync(
            sale => sale.TicketNumber,
            TestContext.Current.CancellationToken);
        context.Payments.AddRange(
            new PaymentRecord { SaleId = sales["T-1"].Id, PaymentMethodId = 1, AmountAr = 50_000 },
            new PaymentRecord { SaleId = sales["T-2"].Id, PaymentMethodId = 1, AmountAr = 30_000 },
            new PaymentRecord { SaleId = sales["T-3"].Id, PaymentMethodId = 2, AmountAr = 25_000 },
            new PaymentRecord { SaleId = sales["T-4"].Id, PaymentMethodId = 1, AmountAr = 15_000 },
            new PaymentRecord { SaleId = sales["T-4"].Id, PaymentMethodId = 3, AmountAr = 10_000 });
        await context.SaveChangesAsync(TestContext.Current.CancellationToken);
        context.CashMovements.Add(new CashMovementRecord
        {
            CashSessionId = session.Id,
            Type = "Expense",
            AmountAr = -3_000,
            Reason = "Transport",
            UserId = ownerId,
            CreatedAtUtc = AtUtc
        });
        await context.SaveChangesAsync(TestContext.Current.CancellationToken);

        var result = await store.CloseAsync(
            111_000,
            20_000,
            "Écart constaté au comptage",
            ownerId,
            AtUtc,
            TestContext.Current.CancellationToken);

        result.Outcome.ShouldBe(CashSessionCloseOutcome.Succeeded);
        result.Summary!.CashSalesAr.ShouldBe(95_000);
        result.Summary.OtherPaymentsTotalAr.ShouldBe(35_000);
        result.Summary.ExpectedCashAr.ShouldBe(112_000);
        result.Summary.VarianceAr.ShouldBe(-1_000);
        result.Summary.RemittanceAr.ShouldBe(91_000);
        result.Summary.CashSessionId.ShouldBe(session.Id);
        result.Summary.BusinessDate.ShouldBe(BusinessDate);
        result.Summary.SellerDisplayName.ShouldBe("Propriétaire");
        result.Summary.TicketNumbers.ShouldBe(["T-1", "T-2", "T-3", "T-4"]);
        session.Status.ShouldBe("Closed");
        session.RemittanceAr.ShouldBe(91_000);
        session.VarianceReason.ShouldBe("Écart constaté au comptage");
        var remittance = await context.CashRemittances.SingleAsync(TestContext.Current.CancellationToken);
        remittance.CashSessionId.ShouldBe(session.Id);
        remittance.AmountAr.ShouldBe(91_000);
        remittance.CreatedByUserId.ShouldBe(ownerId);
        (await context.AuditLogs.CountAsync(
            log => log.Action == "CashSessionClosed",
            TestContext.Current.CancellationToken)).ShouldBe(1);
        var backupService = new SqliteBackupService(
            context,
            TimeProvider.System,
            new EmptyRemovableDriveCatalog());
        var backup = await new SqliteCashSessionBackup(backupService)
            .CreateAfterCloseAsync(TestContext.Current.CancellationToken);
        backup.IsSuccess.ShouldBeTrue();
        File.Exists(backup.Value).ShouldBeTrue();
        var backupOptions = new DbContextOptionsBuilder<UTechDbContext>()
            .UseSqlite($"Data Source={backup.Value};Pooling=False")
            .Options;
        await using var backupContext = new UTechDbContext(backupOptions);
        var backedUpSession = await backupContext.CashSessions.SingleAsync(
            TestContext.Current.CancellationToken);
        backedUpSession.Status.ShouldBe("Closed");
        (await backupContext.CashRemittances.SingleAsync(TestContext.Current.CancellationToken))
            .AmountAr.ShouldBe(91_000);

        var secondClose = await store.CloseAsync(
            111_000, 20_000, "Second close attempt", ownerId, AtUtc,
            TestContext.Current.CancellationToken);
        secondClose.Outcome.ShouldBe(CashSessionCloseOutcome.NoOpenSession);
    }

    [Fact]
    public async Task CloseSession_VarianceWithoutReasonDoesNotCloseSession()
    {
        await using var database = new SqliteTestDatabase();
        await database.InitializeAsync();
        var ownerId = await CreateOwnerAsync(database);
        await using var context = database.CreateContext();
        var store = new EfCashSessionStore(context);
        await store.OpenAsync(
            20_000, ownerId, AtUtc, BusinessDate, TestContext.Current.CancellationToken);

        var result = await store.CloseAsync(
            19_000,
            10_000,
            string.Empty,
            ownerId,
            AtUtc,
            TestContext.Current.CancellationToken);

        result.Outcome.ShouldBe(CashSessionCloseOutcome.VarianceReasonRequired);
        (await context.CashSessions.SingleAsync(TestContext.Current.CancellationToken))
            .Status.ShouldBe("Open");
        (await context.AuditLogs.CountAsync(
            log => log.Action == "CashSessionClosed",
            TestContext.Current.CancellationToken)).ShouldBe(0);
    }

    [Fact]
    public async Task Migration_PersistCashRemittancePreservesExistingOpenSession()
    {
        await using var database = new SqliteTestDatabase("20261105145411_CloseCashSession");
        await database.InitializeAsync();
        var ownerId = await database.InsertLegacyUserAsync(
            "owner",
            "Propriétaire",
            AtUtc,
            TestContext.Current.CancellationToken);
        await using var context = database.CreateContext();
        var store = new EfCashSessionStore(context);
        await store.OpenAsync(
            20_000, ownerId, AtUtc, BusinessDate, TestContext.Current.CancellationToken);

        await context.Database.MigrateAsync(TestContext.Current.CancellationToken);

        (await context.CashSessions.AsNoTracking().SingleAsync(TestContext.Current.CancellationToken))
            .Status.ShouldBe("Open");
        (await context.CashRemittances.CountAsync(TestContext.Current.CancellationToken)).ShouldBe(0);
    }

    [Fact]
    public async Task Migration_AddSalesSchemaUpgradesExistingWholesaleCatalogWithoutDataLoss()
    {
        await using var database = new SqliteTestDatabase("20261105085240_AddProductWholesalePrice");
        await database.InitializeAsync();
        await using var context = database.CreateContext();
        await context.Database.ExecuteSqlInterpolatedAsync(
            $"""
            INSERT INTO "Products"
                ("Code", "Name", "Description", "CategoryId", "Gender", "SalePriceAr",
                 "CostPriceAr", "WholesalePriceAr", "IsActive", "CreatedAtUtc", "ImagePath", "ThumbnailPath")
            VALUES
                ('TSH0001', 'T-shirt existant', NULL, 1, 'Unisex', 25_000,
                 12_000, 20_000, 1, {AtUtc}, NULL, NULL);
            """,
            TestContext.Current.CancellationToken);

        await context.Database.MigrateAsync(TestContext.Current.CancellationToken);

        (await context.CashSessions.CountAsync(TestContext.Current.CancellationToken)).ShouldBe(0);
        (await context.Products.SingleAsync(TestContext.Current.CancellationToken))
            .WholesalePrice.Ariary.ShouldBe(20_000);
    }

    [Fact]
    public async Task NumberSequence_BR10AndBR21UsesIndependentTransactionalSequences()
    {
        await using var database = new SqliteTestDatabase();
        await database.InitializeAsync();
        await using var context = database.CreateContext();
        var sequence = new EfNumberSequence(context);

        await using var transaction = await context.Database.BeginTransactionAsync(
            TestContext.Current.CancellationToken);
        var firstTicket = await sequence.NextTicketNumberAsync(2026, TestContext.Current.CancellationToken);
        var secondTicket = await sequence.NextTicketNumberAsync(2026, TestContext.Current.CancellationToken);
        var firstInvoice = await sequence.NextInvoiceNumberAsync(2026, TestContext.Current.CancellationToken);
        await transaction.CommitAsync(TestContext.Current.CancellationToken);

        firstTicket.ShouldBe("T-2026-000001");
        secondTicket.ShouldBe("T-2026-000002");
        firstInvoice.ShouldBe("F-2026-00001");
    }

    [Fact]
    public async Task Invoice_BR21CreatesOneInvoicePerCompletedSaleAndAuditsReprint()
    {
        await using var database = new SqliteTestDatabase();
        await database.InitializeAsync();
        var ownerId = await CreateOwnerAsync(database);
        var variantId = await CreateVariantAsync(database, ownerId, stock: 2);
        await OpenSessionAsync(database, ownerId);
        await using var context = database.CreateContext();
        var sale = await CreateHandler(context, new TestCurrentUser(Role.Owner, ownerId))
            .ExecuteAsync(CreateCommand(variantId), TestContext.Current.CancellationToken);
        sale.IsSuccess.ShouldBeTrue();
        var store = new EfInvoiceStore(context, new EfNumberSequence(context));
        var customer = new InvoiceCustomerDetails("Client test", null, null);
        var logo = Convert.FromBase64String(
            "iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAIAAACQd1PeAAAADUlEQVR4nGP4z8AAAAMBAQDJ/pLvAAAAAElFTkSuQmCC");
        var shopSettings = await context.ShopSettings.SingleAsync(TestContext.Current.CancellationToken);
        shopSettings.InvoiceLogoBytes = logo;
        await context.SaveChangesAsync(TestContext.Current.CancellationToken);

        var first = await store.CreateOrGetAsync(
            sale.Value.Id, customer, ownerId, true, BusinessDate, AtUtc,
            TestContext.Current.CancellationToken);
        first.Value.ShopLogoBytes.ShouldBe(logo);

        shopSettings.InvoiceLogoBytes = [1, 2, 3];
        await context.SaveChangesAsync(TestContext.Current.CancellationToken);
        var second = await store.CreateOrGetAsync(
            sale.Value.Id, customer, ownerId, true, BusinessDate, AtUtc,
            TestContext.Current.CancellationToken);

        first.IsSuccess.ShouldBeTrue();
        second.IsSuccess.ShouldBeTrue();
        first.Value.Number.ShouldBe("F-2026-00001");
        second.Value.Id.ShouldBe(first.Value.Id);
        second.Value.ShopLogoBytes.ShouldBe(logo);
        (await context.Invoices.CountAsync(TestContext.Current.CancellationToken)).ShouldBe(1);
        (await context.AuditLogs.CountAsync(
            log => log.Action == "InvoiceIssued",
            TestContext.Current.CancellationToken)).ShouldBe(1);
        (await context.AuditLogs.CountAsync(
            log => log.Action == "InvoiceReprinted",
            TestContext.Current.CancellationToken)).ShouldBe(1);
    }

    [Fact]
    public async Task Invoice_BR21RollbackDoesNotConsumeNumber()
    {
        await using var database = new SqliteTestDatabase();
        await database.InitializeAsync();
        var ownerId = await CreateOwnerAsync(database);
        var variantId = await CreateVariantAsync(database, ownerId, stock: 2);
        await OpenSessionAsync(database, ownerId);
        await using var context = database.CreateContext();
        var sale = await CreateHandler(context, new TestCurrentUser(Role.Owner, ownerId))
            .ExecuteAsync(CreateCommand(variantId), TestContext.Current.CancellationToken);
        sale.IsSuccess.ShouldBeTrue();
        await context.Database.ExecuteSqlRawAsync(
            "CREATE TRIGGER FailInvoiceAudit BEFORE INSERT ON AuditLogs " +
            "WHEN NEW.Action = 'InvoiceIssued' BEGIN SELECT RAISE(ABORT, 'injected'); END",
            TestContext.Current.CancellationToken);
        var store = new EfInvoiceStore(context, new EfNumberSequence(context));

        await Should.ThrowAsync<DbUpdateException>(async () =>
            await store.CreateOrGetAsync(
                sale.Value.Id,
                new InvoiceCustomerDetails("Client test", null, null),
                ownerId,
                true,
                BusinessDate,
                AtUtc,
                TestContext.Current.CancellationToken));

        context.ChangeTracker.Clear();
        (await context.Invoices.CountAsync(TestContext.Current.CancellationToken)).ShouldBe(0);
        (await context.NumberCounters.CountAsync(
            counter => counter.Name == "invoice:2026",
            TestContext.Current.CancellationToken)).ShouldBe(0);
        await context.Database.ExecuteSqlRawAsync(
            "DROP TRIGGER FailInvoiceAudit",
            TestContext.Current.CancellationToken);
        var retry = await store.CreateOrGetAsync(
            sale.Value.Id,
            new InvoiceCustomerDetails("Client test", null, null),
            ownerId,
            true,
            BusinessDate,
            AtUtc,
            TestContext.Current.CancellationToken);

        retry.IsSuccess.ShouldBeTrue();
        retry.Value.Number.ShouldBe("F-2026-00001");
    }

    [Fact]
    public async Task Invoice_BR24SellerCanIssueOnlyForCurrentOpenSessionAndOwnerCanIssueForAnyDate()
    {
        await using var database = new SqliteTestDatabase();
        await database.InitializeAsync();
        var ownerId = await CreateOwnerAsync(database);
        var sellerId = await CreateSellerAsync(database);
        var variantId = await CreateVariantAsync(database, ownerId, stock: 2);
        await OpenSessionAsync(database, ownerId);
        await using var context = database.CreateContext();
        var sale = await CreateHandler(context, new TestCurrentUser(Role.Owner, ownerId))
            .ExecuteAsync(CreateCommand(variantId), TestContext.Current.CancellationToken);
        sale.IsSuccess.ShouldBeTrue();
        var sellerStore = new EfInvoiceStore(context, new EfNumberSequence(context));

        var sellerResult = await sellerStore.CreateOrGetAsync(
            sale.Value.Id,
            new InvoiceCustomerDetails("Client test", null, null),
            sellerId,
            false,
            BusinessDate,
            AtUtc,
            TestContext.Current.CancellationToken);

        sellerResult.IsSuccess.ShouldBeTrue();
        var storedSale = await context.Sales.SingleAsync(TestContext.Current.CancellationToken);
        storedSale.BusinessDate = BusinessDate.AddDays(-1);
        await context.SaveChangesAsync(TestContext.Current.CancellationToken);
        var ownerResult = await sellerStore.CreateOrGetAsync(
            sale.Value.Id,
            new InvoiceCustomerDetails("Client test", null, null),
            ownerId,
            true,
            BusinessDate,
            AtUtc,
            TestContext.Current.CancellationToken);
        var sellerDenied = await sellerStore.CreateOrGetAsync(
            sale.Value.Id,
            new InvoiceCustomerDetails("Client test", null, null),
            sellerId,
            false,
            BusinessDate,
            AtUtc,
            TestContext.Current.CancellationToken);

        ownerResult.IsSuccess.ShouldBeTrue();
        sellerDenied.IsSuccess.ShouldBeFalse();
        sellerDenied.Error.Code.ShouldBe("Invoice.AccessDenied");
    }

    [Fact]
    public async Task Invoice_BR23RejectsCancelledSaleWithoutCreatingInvoice()
    {
        await using var database = new SqliteTestDatabase();
        await database.InitializeAsync();
        var ownerId = await CreateOwnerAsync(database);
        var variantId = await CreateVariantAsync(database, ownerId, stock: 1);
        await OpenSessionAsync(database, ownerId);
        await using var context = database.CreateContext();
        var user = new TestCurrentUser(Role.Owner, ownerId);
        var sale = await CreateHandler(context, user)
            .ExecuteAsync(CreateCommand(variantId), TestContext.Current.CancellationToken);
        sale.IsSuccess.ShouldBeTrue();
        var cancelled = await new CancelSaleHandler(
                new EfSalesStore(context, new EfNumberSequence(context)),
                new AuthorizationService(user),
                user,
                new FixedBusinessClock())
            .ExecuteAsync(
                new SaleCancellationCommand(sale.Value.Id, "Erreur de caisse", 1),
                TestContext.Current.CancellationToken);
        cancelled.IsSuccess.ShouldBeTrue();

        var result = await new EfInvoiceStore(context, new EfNumberSequence(context))
            .CreateOrGetAsync(
                sale.Value.Id,
                new InvoiceCustomerDetails("Client", null, null),
                ownerId,
                true,
                BusinessDate,
                AtUtc,
                TestContext.Current.CancellationToken);

        result.IsSuccess.ShouldBeFalse();
        result.Error.Code.ShouldBe("Invoice.SaleCancelled");
        (await context.Invoices.CountAsync(TestContext.Current.CancellationToken)).ShouldBe(0);
    }

    [Fact]
    public async Task Invoice_BR23ReprintOfIssuedInvoiceAfterSaleCancellationIsMarkedCancelled()
    {
        await using var database = new SqliteTestDatabase();
        await database.InitializeAsync();
        var ownerId = await CreateOwnerAsync(database);
        var variantId = await CreateVariantAsync(database, ownerId, stock: 1);
        await OpenSessionAsync(database, ownerId);
        await using var context = database.CreateContext();
        var user = new TestCurrentUser(Role.Owner, ownerId);
        var sale = await CreateHandler(context, user)
            .ExecuteAsync(CreateCommand(variantId), TestContext.Current.CancellationToken);
        sale.IsSuccess.ShouldBeTrue();
        var invoiceStore = new EfInvoiceStore(context, new EfNumberSequence(context));
        var issued = await invoiceStore.CreateOrGetAsync(
            sale.Value.Id,
            new InvoiceCustomerDetails("Client", null, null),
            ownerId,
            true,
            BusinessDate,
            AtUtc,
            TestContext.Current.CancellationToken);
        issued.IsSuccess.ShouldBeTrue();
        var cancelled = await new CancelSaleHandler(
                new EfSalesStore(context, new EfNumberSequence(context)),
                new AuthorizationService(user),
                user,
                new FixedBusinessClock())
            .ExecuteAsync(
                new SaleCancellationCommand(sale.Value.Id, "Erreur de caisse", 1),
                TestContext.Current.CancellationToken);
        cancelled.IsSuccess.ShouldBeTrue();

        var reprint = await invoiceStore.CreateOrGetAsync(
            sale.Value.Id,
            new InvoiceCustomerDetails("Client", null, null),
            ownerId,
            true,
            BusinessDate,
            AtUtc,
            TestContext.Current.CancellationToken);

        reprint.IsSuccess.ShouldBeTrue();
        reprint.Value.Id.ShouldBe(issued.Value.Id);
        reprint.Value.IsCancelled.ShouldBeTrue();
        (await context.AuditLogs.CountAsync(
            log => log.Action == "InvoiceReprinted",
            TestContext.Current.CancellationToken)).ShouldBe(1);
    }

    [Fact]
    public async Task Invoice_PdfGenerationFailureKeepsInvoicePersistedForRetry()
    {
        await using var database = new SqliteTestDatabase();
        await database.InitializeAsync();
        var ownerId = await CreateOwnerAsync(database);
        var variantId = await CreateVariantAsync(database, ownerId, stock: 1);
        await OpenSessionAsync(database, ownerId);
        await using var context = database.CreateContext();
        var user = new TestCurrentUser(Role.Owner, ownerId);
        var sale = await CreateHandler(context, user)
            .ExecuteAsync(CreateCommand(variantId), TestContext.Current.CancellationToken);
        sale.IsSuccess.ShouldBeTrue();
        var handler = new IssueInvoiceHandler(
            new EfInvoiceStore(context, new EfNumberSequence(context)),
            new FailedInvoicePdfRenderer(),
            new AuthorizationService(user),
            user,
            new FixedBusinessClock());

        var result = await handler.ExecuteAsync(
            sale.Value.Id,
            new InvoiceCustomerDetails("Client", null, null),
            TestContext.Current.CancellationToken);

        result.IsSuccess.ShouldBeFalse();
        result.Error.Message.ShouldContain("Réessayez");
        (await context.Invoices.CountAsync(TestContext.Current.CancellationToken)).ShouldBe(1);
        (await context.NumberCounters.SingleAsync(
            counter => counter.Name == "invoice:2026",
            TestContext.Current.CancellationToken)).Value.ShouldBe(1);
        (await context.AuditLogs.CountAsync(
            log => log.Action == "InvoiceIssued",
            TestContext.Current.CancellationToken)).ShouldBe(1);
    }

    private static CompleteSaleHandler CreateHandler(UTechDbContext context, ICurrentUser user)
    {
        var authorization = new AuthorizationService(user);
        var discountPolicyHandler = new GetCartDiscountPolicyHandler(
            new UnusedDiscountPolicyStore(),
            authorization,
            user);
        return new CompleteSaleHandler(
            new EfSalesStore(context, new EfNumberSequence(context)),
            authorization,
            user,
            new FixedBusinessClock(),
            discountPolicyHandler);
    }

    private static CompleteSaleCommand CreateCommand(long variantId, int quantity = 1) =>
        new(
            [new SaleCartLine(variantId, quantity, 0, 0)],
            0,
            0,
            [new SalePayment(1, 25_000, 30_000, null)]);

    private static HeldCartStore CreateHeldCartStore(long variantId, int quantity)
    {
        var store = new HeldCartStore();
        store.Hold(new HeldCart(
            Guid.NewGuid(),
            [new HeldCartLine(variantId, quantity, 0, 0)],
            0,
            0,
            AtUtc));
        return store;
    }

    private static async Task<long> CreateVariantAsync(
        SqliteTestDatabase database,
        long actorId,
        int stock)
    {
        await using var context = database.CreateContext();
        var previousVariantId = await context.ProductVariants
            .MaxAsync(variant => (long?)variant.Id, TestContext.Current.CancellationToken) ?? 0;
        var saved = await new EfCatalogStore(context).CreateProductAsync(
            new CreateProductCommand(
                "T-shirt coton",
                null,
                1,
                ProductGender.Unisex,
                25_000,
                12_000,
                [new ProductVariantRequest(1, 1, null)],
                WholesalePriceAr: 20_000),
            actorId,
            AtUtc,
            TestContext.Current.CancellationToken);
        saved.Outcome.ShouldBe(CatalogSaveOutcome.Succeeded);
        var variantId = await context.ProductVariants
            .Where(variant => variant.Id > previousVariantId)
            .Select(variant => variant.Id)
            .SingleAsync(TestContext.Current.CancellationToken);
        var movement = await new EfInventoryStore(context).RecordMovementAsync(
            new RecordStockMovementCommand(variantId, StockMovementType.Receipt, stock, 12_000, null),
            actorId,
            AtUtc,
            BusinessDate,
            TestContext.Current.CancellationToken);
        movement.ShouldBe(StockMovementSaveOutcome.Succeeded);
        return variantId;
    }

    private static async Task<long> CreateReportingVariantAsync(
        UTechDbContext context,
        long actorId,
        string productName,
        long categoryId,
        long? costPriceAr)
    {
        var saved = await new EfCatalogStore(context).CreateProductAsync(
            new CreateProductCommand(
                productName,
                null,
                categoryId,
                ProductGender.Unisex,
                100,
                costPriceAr,
                [new ProductVariantRequest(1, 1, null)],
                WholesalePriceAr: 80),
            actorId,
            AtUtc,
            TestContext.Current.CancellationToken);
        saved.Outcome.ShouldBe(CatalogSaveOutcome.Succeeded);
        var variantId = await context.ProductVariants
            .Where(variant => variant.Product.Name == productName)
            .Select(variant => variant.Id)
            .SingleAsync(TestContext.Current.CancellationToken);
        var stock = await new EfInventoryStore(context).RecordMovementAsync(
            new RecordStockMovementCommand(variantId, StockMovementType.Receipt, 5, costPriceAr, null),
            actorId,
            AtUtc,
            BusinessDate,
            TestContext.Current.CancellationToken);
        stock.ShouldBe(StockMovementSaveOutcome.Succeeded);
        return variantId;
    }

    private static async Task<long[]> CreateProductVariantsAsync(
        SqliteTestDatabase database,
        long actorId)
    {
        await using var context = database.CreateContext();
        var saved = await new EfCatalogStore(context).CreateProductAsync(
            new CreateProductCommand(
                "T-shirt coton",
                null,
                1,
                ProductGender.Unisex,
                25_000,
                12_000,
                [
                    new ProductVariantRequest(1, 3, null),
                    new ProductVariantRequest(4, 4, null),
                    new ProductVariantRequest(1, 4, null)
                ],
                WholesalePriceAr: 20_000),
            actorId,
            AtUtc,
            TestContext.Current.CancellationToken);
        saved.Outcome.ShouldBe(CatalogSaveOutcome.Succeeded);
        var variantIds = await context.ProductVariants
            .OrderBy(variant => variant.ColorId)
            .ThenBy(variant => variant.SizeId)
            .Select(variant => variant.Id)
            .ToArrayAsync(TestContext.Current.CancellationToken);
        foreach (var variantId in variantIds)
        {
            var movement = await new EfInventoryStore(context).RecordMovementAsync(
                new RecordStockMovementCommand(variantId, StockMovementType.Receipt, 5, 12_000, null),
                actorId,
                AtUtc,
                BusinessDate,
                TestContext.Current.CancellationToken);
            movement.ShouldBe(StockMovementSaveOutcome.Succeeded);
        }

        return variantIds;
    }

    private static SaleRecord CreateCashSale(
        long sessionId,
        long sellerId,
        string ticketNumber,
        long totalAr) =>
        new()
        {
            TicketNumber = ticketNumber,
            CashSessionId = sessionId,
            SoldByUserId = sellerId,
            CreatedAtUtc = AtUtc,
            BusinessDate = BusinessDate,
            SubtotalAr = totalAr,
            DiscountAr = 0,
            TotalAr = totalAr,
            Status = "Completed"
        };

    private static async Task<long> CreateOwnerAsync(SqliteTestDatabase database)
    {
        await using var context = database.CreateContext();
        var owner = User.Create(
            "owner",
            "Propriétaire",
            Role.Owner,
            new PasswordHash("hash", "salt", 600_000),
            AtUtc).Value;
        (await new EfIdentityStore(context).CreateInitialOwnerAsync(
            owner,
            new ShopProfile("Boutique U", null, null, null, null),
            TestContext.Current.CancellationToken)).ShouldBeTrue();
        return owner.Id;
    }

    private static async Task<long> CreateSellerAsync(SqliteTestDatabase database)
    {
        await using var context = database.CreateContext();
        var seller = User.Create(
            "seller",
            "Vendeur",
            Role.Seller,
            new PasswordHash("hash", "salt", 600_000),
            AtUtc).Value;
        context.Users.Add(seller);
        await context.SaveChangesAsync(TestContext.Current.CancellationToken);
        return seller.Id;
    }

    private static async Task OpenSessionAsync(SqliteTestDatabase database, long ownerId)
    {
        await using var context = database.CreateContext();
        var result = await new EfCashSessionStore(context).OpenAsync(
            0,
            ownerId,
            AtUtc,
            BusinessDate,
            TestContext.Current.CancellationToken);
        result.ShouldBe(CashSessionOpenOutcome.Succeeded);
    }

    private static async Task ConfigurePrinterAsync(UTechDbContext context)
    {
        var settings = await context.ShopSettings.SingleAsync(TestContext.Current.CancellationToken);
        settings.PrinterName = "Thermal-80";
        await context.SaveChangesAsync(TestContext.Current.CancellationToken);
    }

    private sealed class FixedBusinessClock(DateOnly? today = null) : IBusinessClock
    {
        public DateTime UtcNow => AtUtc;

        public DateOnly Today => today ?? BusinessDate;

        public DateOnly ToBusinessDate(DateTime utc) => DateOnly.FromDateTime(utc);
    }

    private sealed class EmptyRemovableDriveCatalog : IRemovableDriveCatalog
    {
        public IReadOnlyList<string> GetReadyDriveRoots() => [];
    }

    private sealed class TestCurrentUser(Role role, long id) : ICurrentUser
    {
        public long Id { get; } = id;

        public Role Role { get; } = role;

        public bool MustChangePassword => false;
    }

    private sealed class UnusedDiscountPolicyStore : ICartDiscountPolicyStore
    {
        public Task<int> GetMaximumSellerDiscountBasisPointsAsync(CancellationToken cancellationToken) =>
            throw new InvalidOperationException("Owner discount policy must not read the seller setting.");
    }

    private sealed class SuccessfulReceiptPrinter : IReceiptPrinter
    {
        public int PrintCount { get; private set; }

        public Task<UTech.Domain.Common.Result> PrintAsync(
            ReceiptDocument document,
            PrinterSettings settings,
            CancellationToken cancellationToken)
        {
            PrintCount++;
            return Task.FromResult(UTech.Domain.Common.Result.Success());
        }

    }

    private sealed class FailedReceiptPrinter : IReceiptPrinter
    {
        public int PrintCount { get; private set; }

        public Func<Task>? OnPrint { get; init; }

        public async Task<UTech.Domain.Common.Result> PrintAsync(
            ReceiptDocument document,
            PrinterSettings settings,
            CancellationToken cancellationToken)
        {
            PrintCount++;
            if (OnPrint is not null)
            {
                await OnPrint();
            }

            return UTech.Domain.Common.Result.Failure(
                new UTech.Domain.Common.Error("Printer.Unavailable", "Imprimante indisponible."));
        }

    }

    private sealed class FailedInvoicePdfRenderer : IInvoicePdfRenderer
    {
        public UTech.Domain.Common.Result<byte[]> Render(InvoiceDocument document) =>
            UTech.Domain.Common.Result<byte[]>.Failure(new UTech.Domain.Common.Error(
                "Invoice.Pdf.GenerationFailed",
                "Le PDF de la facture n'a pas pu être généré. Réessayez."));
    }
}
