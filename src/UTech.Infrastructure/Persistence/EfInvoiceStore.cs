using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using UTech.Application.Abstractions;
using UTech.Application.Features.Invoices;
using UTech.Application.Features.Sales;
using UTech.Domain.Common;
using UTech.Infrastructure.Persistence.Entities;

namespace UTech.Infrastructure.Persistence;

public sealed class EfInvoiceStore(
    UTechDbContext context,
    INumberSequence numberSequence) : IInvoiceStore
{
    public async Task<Result<InvoiceData>> CreateOrGetAsync(
        long saleId,
        InvoiceCustomerDetails customer,
        long actorUserId,
        bool isOwner,
        DateOnly businessDate,
        DateTime issuedAtUtc,
        CancellationToken cancellationToken)
    {
        await SqliteWriteGate.Semaphore.WaitAsync(cancellationToken);
        try
        {
            await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);
            var sale = await context.Sales.AsNoTracking()
                .SingleOrDefaultAsync(item => item.Id == saleId, cancellationToken);
            if (sale is null)
            {
                return Failure("Invoice.SaleNotFound", "La vente sélectionnée est introuvable.");
            }

            if (!isOwner)
            {
                var currentSessionId = await context.CashSessions.AsNoTracking()
                    .Where(session => session.Status == "Open" && session.BusinessDate == businessDate)
                    .Select(session => (long?)session.Id)
                    .SingleOrDefaultAsync(cancellationToken);
                if (currentSessionId != sale.CashSessionId || sale.BusinessDate != businessDate)
                {
                    return Failure(
                        "Invoice.AccessDenied",
                        "Le Vendeur peut facturer uniquement les ventes de la session et du jour courants.");
                }
            }

            var existing = await context.Invoices.AsNoTracking()
                .SingleOrDefaultAsync(invoice => invoice.SaleId == saleId, cancellationToken);
            if (existing is not null)
            {
                AddAudit("InvoiceReprinted", existing.Id, existing.Number, actorUserId, issuedAtUtc);
                await context.SaveChangesAsync(cancellationToken);
                await transaction.CommitAsync(cancellationToken);
                return Result<InvoiceData>.Success(await LoadDataAsync(existing, sale.Status == "Cancelled", cancellationToken));
            }

            if (sale.Status != "Completed")
            {
                return Failure("Invoice.SaleCancelled", "Une vente annulée ne peut pas recevoir une nouvelle facture.");
            }

            var settings = await context.ShopSettings.AsNoTracking()
                .SingleAsync(item => item.Id == 1, cancellationToken);
            var number = await numberSequence.NextInvoiceNumberAsync(businessDate.Year, cancellationToken);
            var invoice = new InvoiceRecord
            {
                SaleId = sale.Id,
                Number = number,
                IssuedAtUtc = issuedAtUtc,
                BusinessDate = businessDate,
                CustomerName = customer.Name,
                CustomerNif = customer.Nif,
                CustomerAddress = customer.Address,
                ShopName = settings.ShopName,
                ShopAddress = settings.Address,
                ShopPhone = settings.Phone,
                ShopNif = settings.Nif,
                ShopStat = settings.Stat,
                ShopLogoBytes = settings.InvoiceLogoBytes?.ToArray(),
                SubtotalAr = sale.SubtotalAr,
                DiscountAr = sale.DiscountAr,
                TotalAr = sale.TotalAr
            };
            context.Invoices.Add(invoice);
            await context.SaveChangesAsync(cancellationToken);

            var saleLines = await context.SaleLines.AsNoTracking()
                .Where(line => line.SaleId == saleId)
                .OrderBy(line => line.Id)
                .ToArrayAsync(cancellationToken);
            context.InvoiceLines.AddRange(saleLines.Select(line => new InvoiceLineRecord
            {
                InvoiceId = invoice.Id,
                Description = line.DescriptionSnapshot,
                Quantity = line.Quantity,
                UnitPriceAr = line.UnitPriceAr,
                DiscountAr = line.LineDiscountAr,
                TotalAr = line.LineTotalAr,
                IsWholesale = line.PriceTier == nameof(SalePriceTier.Wholesale)
            }));

            var payments = await (
                from payment in context.Payments.AsNoTracking()
                join method in context.PaymentMethods.AsNoTracking()
                    on payment.PaymentMethodId equals method.Id
                where payment.SaleId == saleId
                orderby payment.Id
                select new InvoicePaymentRecord
                {
                    InvoiceId = invoice.Id,
                    Method = method.Name,
                    AmountAr = payment.AmountAr
                }).ToArrayAsync(cancellationToken);
            context.InvoicePayments.AddRange(payments);
            AddAudit("InvoiceIssued", invoice.Id, invoice.Number, actorUserId, issuedAtUtc);
            await context.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);

            return Result<InvoiceData>.Success(await LoadDataAsync(invoice, false, cancellationToken));
        }
        finally
        {
            SqliteWriteGate.Semaphore.Release();
        }
    }

    private async Task<InvoiceData> LoadDataAsync(
        InvoiceRecord invoice,
        bool isCancelled,
        CancellationToken cancellationToken)
    {
        var lines = await context.InvoiceLines.AsNoTracking()
            .Where(line => line.InvoiceId == invoice.Id)
            .OrderBy(line => line.Id)
            .Select(line => new InvoiceLine(
                line.Description,
                line.Quantity,
                line.UnitPriceAr,
                line.DiscountAr,
                line.TotalAr,
                line.IsWholesale))
            .ToArrayAsync(cancellationToken);
        var payments = await context.InvoicePayments.AsNoTracking()
            .Where(payment => payment.InvoiceId == invoice.Id)
            .OrderBy(payment => payment.Id)
            .Select(payment => new InvoicePayment(payment.Method, payment.AmountAr))
            .ToArrayAsync(cancellationToken);
        return new InvoiceData(
            invoice.Id,
            invoice.SaleId,
            invoice.Number,
            invoice.BusinessDate,
            invoice.CustomerName,
            invoice.CustomerNif,
            invoice.CustomerAddress,
            invoice.ShopName,
            invoice.ShopAddress,
            invoice.ShopPhone,
            invoice.ShopNif,
            invoice.ShopStat,
            invoice.SubtotalAr,
            invoice.DiscountAr,
            invoice.TotalAr,
            isCancelled,
            lines,
            payments,
            invoice.ShopLogoBytes?.ToArray());
    }

    private void AddAudit(
        string action,
        long invoiceId,
        string invoiceNumber,
        long actorUserId,
        DateTime atUtc) =>
        context.AuditLogs.Add(new AuditLog
        {
            AtUtc = atUtc,
            UserId = actorUserId,
            Action = action,
            EntityType = "Invoice",
            EntityId = invoiceId,
            DetailsJson = JsonSerializer.Serialize(new { invoiceNumber })
        });

    private static Result<InvoiceData> Failure(string code, string message) =>
        Result<InvoiceData>.Failure(new Error(code, message));
}
