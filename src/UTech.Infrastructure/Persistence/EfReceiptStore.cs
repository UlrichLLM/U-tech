using Microsoft.EntityFrameworkCore;
using UTech.Application.Abstractions;
using UTech.Application.Features.Printing;
using UTech.Application.Features.Sales;
using UTech.Domain.Identity;
using UTech.Infrastructure.Persistence.Entities;

namespace UTech.Infrastructure.Persistence;

public sealed class EfReceiptStore(UTechDbContext context, IBusinessClock businessClock) : IReceiptStore
{
    public async Task<ReceiptPrintData?> GetAsync(
        long saleId,
        long actorUserId,
        bool isOwner,
        CancellationToken cancellationToken,
        bool isDuplicate = false)
    {
        if (!isOwner
            && !await context.Users.AsNoTracking()
                .AnyAsync(
                    user => user.Id == actorUserId && user.Role == Role.Seller,
                    cancellationToken))
        {
            return null;
        }

        var currentSessionId = isOwner
            ? null
            : await context.CashSessions.AsNoTracking()
                .Where(session => session.Status == "Open" && session.BusinessDate == businessClock.Today)
                .Select(session => (long?)session.Id)
                .SingleOrDefaultAsync(cancellationToken);
        if (!isOwner && currentSessionId is null)
        {
            return null;
        }

        var sale = await context.Sales.AsNoTracking()
            .Where(item => item.Id == saleId
                && (item.Status == "Completed" || item.Status == "Cancelled")
                && (isOwner
                    || (item.CashSessionId == currentSessionId && item.BusinessDate == businessClock.Today)))
            .Select(item => new
            {
                item.TicketNumber,
                item.BusinessDate,
                item.CreatedAtUtc,
                item.SoldByUserId,
                item.Status,
                item.SubtotalAr,
                item.DiscountAr,
                item.TotalAr,
                SellerName = context.Users
                    .Where(user => user.Id == item.SoldByUserId)
                    .Select(user => user.DisplayName)
                    .Single()
            })
            .SingleOrDefaultAsync(cancellationToken);
        if (sale is null)
        {
            return null;
        }

        var lines = await context.SaleLines.AsNoTracking()
            .Where(line => line.SaleId == saleId)
            .OrderBy(line => line.Id)
            .Select(line => new
            {
                line.DescriptionSnapshot,
                line.Quantity,
                line.UnitPriceAr,
                line.LineTotalAr,
                line.PriceTier
            })
            .ToArrayAsync(cancellationToken);
        var receiptLines = lines.Select(line => new ReceiptLineData(
            line.DescriptionSnapshot,
            line.Quantity,
            line.UnitPriceAr,
            line.LineTotalAr,
            Enum.Parse<SalePriceTier>(line.PriceTier))).ToArray();
        var payments = await (
            from payment in context.Payments.AsNoTracking()
            join method in context.PaymentMethods.AsNoTracking()
                on payment.PaymentMethodId equals method.Id
            where payment.SaleId == saleId
            orderby payment.Id
            select new ReceiptPaymentData(
                method.Name,
                payment.AmountAr,
                method.IsCash,
                payment.TenderedAr,
                payment.ChangeAr,
                payment.Reference))
            .ToArrayAsync(cancellationToken);
        var settings = await context.ShopSettings.AsNoTracking()
            .Where(item => item.Id == 1)
            .Select(item => new ReceiptSettingsSnapshot(
                item.ShopName,
                item.Address,
                item.Phone,
                item.Nif,
                item.Stat,
                item.TicketFooter,
                item.PrinterName,
                item.ReceiptColumns,
                item.PrinterEscPosCodePageIndex,
                item.PrinterDotNetCodePage))
            .SingleAsync(cancellationToken);
        var createdAtUtc = DateTime.SpecifyKind(sale.CreatedAtUtc, DateTimeKind.Utc);
        var businessTime = UTech.Application.Time.BusinessClock.ToBusinessDateTime(createdAtUtc);

        return new ReceiptPrintData(
            new ReceiptSaleData(
                new ReceiptShopData(
                    settings.ShopName,
                    settings.Address,
                    settings.Phone,
                    settings.Nif,
                    settings.Stat),
                sale.TicketNumber,
                sale.BusinessDate,
                TimeOnly.FromDateTime(businessTime),
                sale.SellerName,
                sale.SubtotalAr,
                sale.DiscountAr,
                sale.TotalAr,
                receiptLines,
                payments,
                settings.TicketFooter,
                IsDuplicate: isDuplicate,
                IsCancelled: sale.Status == "Cancelled"),
            new PrinterSettings(
                settings.PrinterName,
                settings.ReceiptColumns,
                settings.EscPosCodePageIndex,
                settings.DotNetCodePage));
    }

    public async Task RecordReprintAsync(
        long saleId,
        long actorUserId,
        CancellationToken cancellationToken)
    {
        context.AuditLogs.Add(new AuditLog
        {
            AtUtc = businessClock.UtcNow,
            UserId = actorUserId,
            Action = "ReceiptReprinted",
            EntityType = "Sale",
            EntityId = saleId
        });
        await context.SaveChangesAsync(cancellationToken);
    }

    private sealed record ReceiptSettingsSnapshot(
        string ShopName,
        string? Address,
        string? Phone,
        string? Nif,
        string? Stat,
        string? TicketFooter,
        string? PrinterName,
        int ReceiptColumns,
        int EscPosCodePageIndex,
        int DotNetCodePage);
}
