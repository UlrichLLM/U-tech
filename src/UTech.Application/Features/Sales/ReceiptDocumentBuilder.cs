using System.Globalization;
using UTech.Domain.Common;

namespace UTech.Application.Features.Sales;

public static class ReceiptDocumentBuilder
{
    public const int DefaultColumns = 42;
    private const int MinimumColumns = 20;
    private const int MaximumColumns = 64;

    public static ReceiptDocument Build(
        ReceiptSaleData sale,
        ReceiptLabels labels,
        int columns = DefaultColumns)
    {
        ArgumentNullException.ThrowIfNull(sale);
        ArgumentNullException.ThrowIfNull(labels);
        ArgumentNullException.ThrowIfNull(sale.Shop);
        ArgumentNullException.ThrowIfNull(sale.Lines);
        ArgumentNullException.ThrowIfNull(sale.Payments);
        if (columns is < MinimumColumns or > MaximumColumns)
        {
            throw new ArgumentOutOfRangeException(nameof(columns));
        }

        var blocks = new List<ReceiptBlock>
        {
            new ReceiptTextBlock(sale.Shop.Name, ReceiptTextAlignment.Center, ReceiptTextStyle.Emphasis)
        };
        AddOptionalText(blocks, sale.Shop.Address, ReceiptTextAlignment.Center);
        AddOptionalText(blocks, sale.Shop.Phone is { Length: > 0 } phone
            ? $"{labels.Telephone} : {phone}"
            : null, ReceiptTextAlignment.Center);
        if (sale.Shop.Nif is { Length: > 0 } || sale.Shop.Stat is { Length: > 0 })
        {
            var nifValue = sale.Shop.Nif is { Length: > 0 } ? $"{labels.Nif} : {sale.Shop.Nif}" : null;
            var statValue = sale.Shop.Stat is { Length: > 0 } ? $"{labels.Stat} : {sale.Shop.Stat}" : null;
            AddOptionalText(
                blocks,
                string.Join(" | ", new[] { nifValue, statValue }.OfType<string>()),
                ReceiptTextAlignment.Center);
        }

        if (sale.IsDuplicate)
        {
            blocks.Add(new ReceiptTextBlock("DUPLICATA", ReceiptTextAlignment.Center, ReceiptTextStyle.Emphasis));
        }

        if (sale.IsCancelled)
        {
            blocks.Add(new ReceiptTextBlock("*** ANNULE ***", ReceiptTextAlignment.Center, ReceiptTextStyle.Emphasis));
        }

        blocks.Add(new ReceiptSeparatorBlock());
        blocks.Add(new ReceiptTextBlock($"{labels.Ticket} : {sale.TicketNumber}"));
        blocks.Add(new ReceiptColumnsBlock(
            sale.BusinessDate.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture)
                + " "
                + sale.BusinessTime.ToString("HH:mm", CultureInfo.InvariantCulture),
            $"{labels.Seller} : {sale.SellerName}"));
        blocks.Add(new ReceiptSeparatorBlock());

        foreach (var line in sale.Lines)
        {
            blocks.Add(new ReceiptTextBlock(
                line.PriceTier == SalePriceTier.Wholesale
                    ? $"{line.Description} (gros)"
                    : line.Description));
            blocks.Add(new ReceiptColumnsBlock(
                $"  {line.Quantity} x {FormatAmount(line.UnitPriceAr, false)}",
                FormatAmount(line.TotalAr, false)));
        }

        blocks.Add(new ReceiptSeparatorBlock());
        blocks.Add(new ReceiptColumnsBlock(labels.Subtotal, FormatAmount(sale.SubtotalAr, true)));
        if (sale.DiscountAr != 0)
        {
            blocks.Add(new ReceiptColumnsBlock(
                string.IsNullOrWhiteSpace(sale.DiscountDescription)
                    ? labels.Discount
                    : sale.DiscountDescription.Trim(),
                FormatAmount(checked(-sale.DiscountAr), true)));
        }

        blocks.Add(new ReceiptColumnsBlock(labels.Total, FormatAmount(sale.TotalAr, true), ReceiptTextStyle.Emphasis));
        blocks.Add(new ReceiptSeparatorBlock());

        foreach (var payment in sale.Payments)
        {
            var amount = payment.IsCash && payment.TenderedAr is { } tendered
                ? tendered
                : payment.AmountAr;
            blocks.Add(new ReceiptColumnsBlock(
                payment.PaymentMethodName,
                FormatAmount(amount, true)));
            if (payment.ChangeAr > 0)
            {
                blocks.Add(new ReceiptColumnsBlock(labels.Change, FormatAmount(payment.ChangeAr, true)));
            }

            AddOptionalText(blocks, payment.Reference is { Length: > 0 } reference
                ? $"{labels.Reference} : {reference}"
                : null);
        }

        if (sale.Payments.Count > 0)
        {
            blocks.Add(new ReceiptSeparatorBlock());
        }

        if (sale.Footer is { Length: > 0 } footer)
        {
            foreach (var line in footer.Split('\n', StringSplitOptions.RemoveEmptyEntries))
            {
                blocks.Add(new ReceiptTextBlock(line.TrimEnd('\r'), ReceiptTextAlignment.Center));
            }
        }

        return new ReceiptDocument(columns, blocks);
    }

    private static string FormatAmount(long amountAr, bool includeCurrency) =>
        includeCurrency
            ? MoneyFormatter.FormatAriary(amountAr)
            : MoneyFormatter.FormatAriaryNumber(amountAr);

    private static void AddOptionalText(
        List<ReceiptBlock> blocks,
        string? text,
        ReceiptTextAlignment alignment = ReceiptTextAlignment.Left)
    {
        if (!string.IsNullOrWhiteSpace(text))
        {
            blocks.Add(new ReceiptTextBlock(text.Trim(), alignment));
        }
    }
}
