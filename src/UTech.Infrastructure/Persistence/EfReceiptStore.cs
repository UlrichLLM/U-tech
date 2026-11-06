using Microsoft.EntityFrameworkCore;
using UTech.Application.Abstractions;
using UTech.Application.Features.Printing;
using UTech.Application.Features.Sales;

namespace UTech.Infrastructure.Persistence;

public sealed class EfReceiptStore(UTechDbContext context) : IReceiptStore
{
    public async Task<ReceiptPrintData?> GetAsync(
        long saleId,
        long actorUserId,
        bool isOwner,
        CancellationToken cancellationToken)
    {
        var sale = await context.Sales.AsNoTracking()
            .Where(item => item.Id == saleId
                && item.Status == "Completed"
                && (isOwner || item.SoldByUserId == actorUserId))
            .Select(item => new
            {
                item.TicketNumber,
                item.BusinessDate,
                item.CreatedAtUtc,
                item.SoldByUserId,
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
            .Select(line => new ReceiptLineData(
                line.DescriptionSnapshot,
                line.Quantity,
                line.UnitPriceAr,
                line.LineTotalAr))
            .ToArrayAsync(cancellationToken);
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
                lines,
                payments,
                null),
            new PrinterSettings(
                settings.PrinterName,
                settings.ReceiptColumns,
                settings.EscPosCodePageIndex,
                settings.DotNetCodePage));
    }

    private sealed record ReceiptSettingsSnapshot(
        string ShopName,
        string? Address,
        string? Phone,
        string? Nif,
        string? Stat,
        string? PrinterName,
        int ReceiptColumns,
        int EscPosCodePageIndex,
        int DotNetCodePage);
}
