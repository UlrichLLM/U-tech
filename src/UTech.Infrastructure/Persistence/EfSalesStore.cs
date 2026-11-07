using Microsoft.EntityFrameworkCore;
using UTech.Application.Abstractions;
using UTech.Application.Features.Sales;
using UTech.Domain.Identity;
using UTech.Domain.Inventory;
using UTech.Domain.Sales;
using UTech.Infrastructure.Persistence.Entities;

namespace UTech.Infrastructure.Persistence;

public sealed class EfSalesStore(
    UTechDbContext context,
    INumberSequence numberSequence) : ISalesStore
{
    public async Task<IReadOnlyList<PaymentMethodOption>> GetActivePaymentMethodsAsync(
        CancellationToken cancellationToken) =>
        await context.PaymentMethods.AsNoTracking()
            .Where(method => method.IsActive)
            .OrderBy(method => method.SortOrder)
            .Select(method => new PaymentMethodOption(
                method.Id,
                method.Code,
                method.Name,
                method.IsCash,
                method.RequiresReference,
                method.IsActive))
            .ToArrayAsync(cancellationToken);

    public async Task<CheckoutSnapshot> GetCheckoutSnapshotAsync(
        IReadOnlyCollection<long> variantIds,
        IReadOnlyCollection<long> paymentMethodIds,
        CancellationToken cancellationToken)
    {
        var session = await context.CashSessions.AsNoTracking()
            .Where(session => session.Status == "Open")
            .Select(session => new { session.Id, session.BusinessDate })
            .SingleOrDefaultAsync(cancellationToken);
        var allowNegativeStock = await context.ShopSettings.AsNoTracking()
            .Where(settings => settings.Id == 1)
            .Select(settings => settings.AllowNegativeStock)
            .SingleAsync(cancellationToken);
        var variants = await context.ProductVariants.AsNoTracking()
            .Where(variant => variantIds.Contains(variant.Id))
            .Include(variant => variant.Product)
            .ToListAsync(cancellationToken);
        var snapshots = new List<SaleVariantSnapshot>(variants.Count);
        foreach (var variant in variants)
        {
            var color = await context.Colors.AsNoTracking()
                .Where(item => item.Id == variant.ColorId)
                .Select(item => item.Name)
                .SingleAsync(cancellationToken);
            var size = await context.Sizes.AsNoTracking()
                .Where(item => item.Id == variant.SizeId)
                .Select(item => item.Label)
                .SingleAsync(cancellationToken);
            snapshots.Add(new SaleVariantSnapshot(
                variant.Id,
                variant.IsActive,
                variant.Product.IsActive,
                variant.Sku.Value,
                $"{variant.Product.Name} · {color} · {size}",
                variant.Product.Name,
                $"{color} · {size}",
                variant.QuantityOnHand,
                variant.Product.SalePrice.Ariary,
                variant.Product.WholesalePrice.Ariary,
                variant.PriceOverride?.Ariary,
                variant.Product.CostPrice?.Ariary,
                variant.ProductId));
        }

        var methods = await context.PaymentMethods.AsNoTracking()
            .Where(method => paymentMethodIds.Contains(method.Id))
            .Select(method => new SalePaymentMethodSnapshot(
                method.Id,
                method.IsCash,
                method.RequiresReference,
                method.IsActive))
            .ToArrayAsync(cancellationToken);
        return new CheckoutSnapshot(
            session?.Id,
            session?.BusinessDate,
            allowNegativeStock,
            snapshots,
            methods);
    }

    public async Task<(CompleteSaleSaveOutcome Outcome, CompletedSale? Sale)> CompleteSaleAsync(
        CompleteSaleCommit commit,
        CancellationToken cancellationToken)
    {
        await SqliteWriteGate.Semaphore.WaitAsync(cancellationToken);
        try
        {
            await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);
            var session = await context.CashSessions.SingleOrDefaultAsync(
                item => item.Id == commit.CashSessionId && item.Status == "Open",
                cancellationToken);
            if (session is null || session.BusinessDate != commit.BusinessDate)
            {
                return (CompleteSaleSaveOutcome.CashSessionClosed, null);
            }

            var settings = await context.ShopSettings.SingleAsync(
                item => item.Id == 1,
                cancellationToken);
            var seller = await context.Users.AsNoTracking().SingleAsync(
                user => user.Id == commit.ActorUserId,
                cancellationToken);
            var maximumDiscount = seller.Role == Role.Owner
                ? 10_000
                : settings.MaxSellerDiscountBp;
            var variants = await context.ProductVariants
                .Where(variant => commit.Lines.Select(line => line.VariantId).Contains(variant.Id))
                .Include(variant => variant.Product)
                .ToDictionaryAsync(variant => variant.Id, cancellationToken);
            if (variants.Count != commit.Lines.Count
                || commit.Lines.Any(line =>
                    !variants.TryGetValue(line.VariantId, out var variant)
                    || !variant.IsActive
                    || !variant.Product.IsActive))
            {
                return (CompleteSaleSaveOutcome.VariantUnavailable, null);
            }

            var wholesaleProductIds = commit.Lines
                .GroupBy(line => variants[line.VariantId].ProductId)
                .Where(group => group.Sum(line => line.Quantity) >= 3)
                .Select(group => group.Key)
                .ToHashSet();
            var pricedLines = new List<CartDiscountLine>(commit.Lines.Count);
            foreach (var line in commit.Lines)
            {
                var variant = variants[line.VariantId];
                var price = wholesaleProductIds.Contains(variant.ProductId)
                    ? variant.Product.WholesalePrice.Ariary
                    : variant.PriceOverride?.Ariary ?? variant.Product.SalePrice.Ariary;
                if (price != line.UnitPriceAr)
                {
                    return (CompleteSaleSaveOutcome.CatalogChanged, null);
                }

                if (!settings.AllowNegativeStock && line.Quantity > variant.QuantityOnHand)
                {
                    return (CompleteSaleSaveOutcome.InsufficientStock, null);
                }

                if (line.LineTotalAr != checked(line.UnitPriceAr * line.Quantity - line.LineDiscountAr))
                {
                    return (CompleteSaleSaveOutcome.CatalogChanged, null);
                }

                pricedLines.Add(new CartDiscountLine(
                    UTech.Domain.Common.Money.FromAriary(price),
                    line.Quantity,
                    line.DiscountBasisPoints,
                    line.DiscountAmountAr));
            }

            var totals = CartDiscountCalculator.Calculate(
                pricedLines,
                commit.GlobalDiscountBasisPoints,
                commit.GlobalDiscountAmountAr,
                maximumDiscount);
            if (!totals.IsSuccess
                || totals.Value.Subtotal.Ariary != commit.SubtotalAr
                || totals.Value.TotalDiscount.Ariary != commit.DiscountAr
                || totals.Value.Total.Ariary != commit.TotalAr)
            {
                return (CompleteSaleSaveOutcome.CatalogChanged, null);
            }

            var paymentMethodIds = commit.Payments.Select(payment => payment.PaymentMethodId).Distinct().ToArray();
            var methods = await context.PaymentMethods
                .Where(method => paymentMethodIds.Contains(method.Id))
                .ToDictionaryAsync(method => method.Id, cancellationToken);
            if (methods.Count != paymentMethodIds.Length
                || methods.Values.Any(method => !method.IsActive))
            {
                return (CompleteSaleSaveOutcome.PaymentMethodUnavailable, null);
            }

            var allocation = PaymentAllocationCalculator.Calculate(
                commit.TotalAr,
                commit.Payments.Select(payment =>
                {
                    var method = methods[payment.PaymentMethodId];
                    return new PaymentAllocationInput(
                        method.Id,
                        method.IsCash,
                        method.RequiresReference,
                        method.IsActive,
                        payment.AmountAr,
                        payment.TenderedAr,
                        payment.Reference);
                }).ToArray());
            if (!allocation.IsSuccess)
            {
                return (CompleteSaleSaveOutcome.PaymentMethodUnavailable, null);
            }

            var ticketNumber = await numberSequence.NextTicketNumberAsync(
                commit.BusinessDate.Year,
                cancellationToken);
            var sale = new SaleRecord
            {
                TicketNumber = ticketNumber,
                CashSessionId = session.Id,
                SoldByUserId = commit.ActorUserId,
                CreatedAtUtc = commit.CreatedAtUtc,
                BusinessDate = commit.BusinessDate,
                SubtotalAr = commit.SubtotalAr,
                DiscountAr = commit.DiscountAr,
                TotalAr = commit.TotalAr,
                Status = "Completed"
            };
            context.Sales.Add(sale);
            await context.SaveChangesAsync(cancellationToken);

            foreach (var line in commit.Lines)
            {
                var variant = variants[line.VariantId];
                var movement = StockMovement.Create(
                    variant.Id,
                    StockMovementType.Sale,
                    -line.Quantity,
                    line.UnitCostSnapshotAr,
                    null,
                    "Sale",
                    sale.Id,
                    commit.ActorUserId,
                    commit.CreatedAtUtc,
                    commit.BusinessDate);
                if (!movement.IsSuccess)
                {
                    throw new InvalidOperationException(
                        $"Validated sale movement failed domain creation: {movement.Error.Code}.");
                }

                var stockResult = movement.Value.ApplyTo(variant, settings.AllowNegativeStock);
                if (!stockResult.IsSuccess)
                {
                    return (CompleteSaleSaveOutcome.InsufficientStock, null);
                }

                context.StockMovements.Add(movement.Value);
                context.SaleLines.Add(new SaleLineRecord
                {
                    SaleId = sale.Id,
                    VariantId = variant.Id,
                    SkuSnapshot = line.SkuSnapshot,
                    DescriptionSnapshot = line.DescriptionSnapshot,
                    Quantity = line.Quantity,
                    UnitPriceAr = line.UnitPriceAr,
                    PriceTier = line.PriceTier.ToString(),
                    LineDiscountAr = line.LineDiscountAr,
                    LineTotalAr = line.LineTotalAr,
                    UnitCostSnapshotAr = line.UnitCostSnapshotAr
                });
            }

            foreach (var payment in allocation.Value.Payments)
            {
                context.Payments.Add(new PaymentRecord
                {
                    SaleId = sale.Id,
                    PaymentMethodId = payment.PaymentMethodId,
                    AmountAr = payment.AmountAr,
                    TenderedAr = payment.TenderedAr,
                    ChangeAr = payment.ChangeAr,
                    Reference = payment.Reference
                });
            }

            context.AuditLogs.Add(new AuditLog
            {
                AtUtc = commit.CreatedAtUtc,
                UserId = commit.ActorUserId,
                Action = "SaleCompleted",
                EntityType = "Sale",
                EntityId = sale.Id,
                DetailsJson = System.Text.Json.JsonSerializer.Serialize(new
                {
                    sale.TicketNumber,
                    sale.TotalAr,
                    sale.CashSessionId
                })
            });
            await context.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return (CompleteSaleSaveOutcome.Succeeded,
                new CompletedSale(sale.Id, sale.TicketNumber, sale.TotalAr));
        }
        catch
        {
            context.ChangeTracker.Clear();
            throw;
        }
        finally
        {
            SqliteWriteGate.Semaphore.Release();
        }
    }

    public async Task<SaleCancellationOutcome> CancelAsync(
        SaleCancellationCommand command,
        long actorUserId,
        DateTime cancelledAtUtc,
        DateOnly businessDate,
        CancellationToken cancellationToken)
    {
        await SqliteWriteGate.Semaphore.WaitAsync(cancellationToken);
        try
        {
            await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);
            var sale = await context.Sales.SingleOrDefaultAsync(
                item => item.Id == command.SaleId,
                cancellationToken);
            if (sale is null)
            {
                return SaleCancellationOutcome.SaleNotFound;
            }

            if (sale.Status != "Completed"
                || await context.SaleCancellations.AnyAsync(
                    item => item.SaleId == sale.Id,
                    cancellationToken))
            {
                return SaleCancellationOutcome.AlreadyCancelled;
            }

            var refundMethod = await context.PaymentMethods.SingleOrDefaultAsync(
                method => method.Id == command.RefundPaymentMethodId && method.IsActive,
                cancellationToken);
            if (refundMethod is null)
            {
                return SaleCancellationOutcome.RefundMethodUnavailable;
            }

            CashSessionRecord? refundSession = null;
            if (refundMethod.IsCash)
            {
                refundSession = await context.CashSessions.SingleOrDefaultAsync(
                    session => session.Status == "Open" && session.BusinessDate == businessDate,
                    cancellationToken);
                if (refundSession is null)
                {
                    return SaleCancellationOutcome.CashSessionRequired;
                }
            }

            var lines = await context.SaleLines
                .Where(line => line.SaleId == sale.Id)
                .ToListAsync(cancellationToken);
            var variants = await context.ProductVariants
                .Where(variant => lines.Select(line => line.VariantId).Contains(variant.Id))
                .ToDictionaryAsync(variant => variant.Id, cancellationToken);
            var settings = await context.ShopSettings.AsNoTracking()
                .SingleAsync(item => item.Id == 1, cancellationToken);
            foreach (var line in lines)
            {
                var variant = variants[line.VariantId];
                var movement = StockMovement.Create(
                    variant.Id,
                    StockMovementType.SaleCancellation,
                    line.Quantity,
                    line.UnitCostSnapshotAr,
                    command.Reason,
                    "SaleCancellation",
                    sale.Id,
                    actorUserId,
                    cancelledAtUtc,
                    businessDate);
                if (!movement.IsSuccess)
                {
                    throw new InvalidOperationException(
                        $"Validated cancellation movement failed domain creation: {movement.Error.Code}.");
                }

                var apply = movement.Value.ApplyTo(variant, settings.AllowNegativeStock);
                if (!apply.IsSuccess)
                {
                    throw new InvalidOperationException(
                        $"Stock restoration failed domain validation: {apply.Error.Code}.");
                }

                context.StockMovements.Add(movement.Value);
            }

            sale.Status = "Cancelled";
            context.SaleCancellations.Add(new SaleCancellationRecord
            {
                SaleId = sale.Id,
                CancelledByUserId = actorUserId,
                CancelledAtUtc = cancelledAtUtc,
                BusinessDate = businessDate,
                Reason = command.Reason,
                RefundPaymentMethodId = refundMethod.Id,
                RefundAr = sale.TotalAr
            });
            if (refundSession is not null)
            {
                context.CashMovements.Add(new CashMovementRecord
                {
                    CashSessionId = refundSession.Id,
                    Type = "Refund",
                    AmountAr = -sale.TotalAr,
                    Reason = command.Reason,
                    UserId = actorUserId,
                    CreatedAtUtc = cancelledAtUtc,
                    ReferenceSaleId = sale.Id
                });
            }

            context.AuditLogs.Add(new AuditLog
            {
                AtUtc = cancelledAtUtc,
                UserId = actorUserId,
                Action = "SaleCancelled",
                EntityType = "Sale",
                EntityId = sale.Id,
                DetailsJson = System.Text.Json.JsonSerializer.Serialize(new
                {
                    command.Reason,
                    RefundMethod = refundMethod.Code,
                    sale.TotalAr
                })
            });
            await context.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return SaleCancellationOutcome.Succeeded;
        }
        catch
        {
            context.ChangeTracker.Clear();
            throw;
        }
        finally
        {
            SqliteWriteGate.Semaphore.Release();
        }
    }

    public async Task<PagedSalesHistory> GetHistoryAsync(
        SalesHistoryQuery query,
        CancellationToken cancellationToken)
    {
        var sales = FilterHistory(context.Sales.AsNoTracking(), query);
        var totalCount = await sales.CountAsync(cancellationToken);
        var items = await sales
            .OrderByDescending(sale => sale.CreatedAtUtc)
            .ThenByDescending(sale => sale.Id)
            .Skip(query.PageIndex * query.PageSize)
            .Take(query.PageSize)
            .Join(
                context.Users.AsNoTracking(),
                sale => sale.SoldByUserId,
                user => user.Id,
                (sale, user) => new SaleHistoryItem(
                    sale.Id,
                    sale.TicketNumber,
                    sale.BusinessDate,
                    sale.CreatedAtUtc,
                    user.DisplayName,
                    sale.TotalAr,
                    sale.Status))
            .ToArrayAsync(cancellationToken);
        return new PagedSalesHistory(items, totalCount, query.PageIndex, query.PageSize);
    }

    public async Task<SaleHistoryDetail?> GetDetailAsync(
        long saleId,
        CancellationToken cancellationToken)
    {
        var sale = await context.Sales.AsNoTracking()
            .Where(item => item.Id == saleId)
            .Join(
                context.Users.AsNoTracking(),
                item => item.SoldByUserId,
                user => user.Id,
                (item, user) => new
                {
                    item.Id,
                    item.TicketNumber,
                    item.BusinessDate,
                    item.CreatedAtUtc,
                    SellerName = user.DisplayName,
                    item.SubtotalAr,
                    item.DiscountAr,
                    item.TotalAr,
                    item.Status
                })
            .SingleOrDefaultAsync(cancellationToken);
        if (sale is null)
        {
            return null;
        }

        var lines = await context.SaleLines.AsNoTracking()
            .Where(line => line.SaleId == saleId)
            .OrderBy(line => line.Id)
            .Select(line => new SaleHistoryLine(
                line.SkuSnapshot,
                line.DescriptionSnapshot,
                line.Quantity,
                line.UnitPriceAr,
                line.LineDiscountAr,
                line.LineTotalAr))
            .ToArrayAsync(cancellationToken);
        var payments = await context.Payments.AsNoTracking()
            .Where(payment => payment.SaleId == saleId)
            .Join(
                context.PaymentMethods.AsNoTracking(),
                payment => payment.PaymentMethodId,
                method => method.Id,
                (payment, method) => new SaleHistoryPayment(
                    method.Name,
                    payment.AmountAr,
                    payment.TenderedAr,
                    payment.ChangeAr,
                    payment.Reference))
            .ToArrayAsync(cancellationToken);
        return new SaleHistoryDetail(
            sale.Id,
            sale.TicketNumber,
            sale.BusinessDate,
            sale.CreatedAtUtc,
            sale.SellerName,
            sale.SubtotalAr,
            sale.DiscountAr,
            sale.TotalAr,
            sale.Status,
            lines,
            payments);
    }

    private static IQueryable<SaleRecord> FilterHistory(
        IQueryable<SaleRecord> sales,
        SalesHistoryQuery query)
    {
        if (!string.IsNullOrWhiteSpace(query.TicketNumber))
        {
            sales = sales.Where(sale => sale.TicketNumber.Contains(query.TicketNumber));
        }

        if (query.FromDate is { } fromDate)
        {
            sales = sales.Where(sale => sale.BusinessDate >= fromDate);
        }

        if (query.ToDate is { } toDate)
        {
            sales = sales.Where(sale => sale.BusinessDate <= toDate);
        }

        if (query.SoldByUserId is { } sellerId)
        {
            sales = sales.Where(sale => sale.SoldByUserId == sellerId);
        }

        return sales;
    }
}
