using System.Globalization;
using UTech.Application.Features.Sales;
using UTech.Domain.Cash;
using UTech.Domain.Common;

namespace UTech.Application.Features.Cash;

public sealed record CashReportLabels(
    string RemittanceSlipTitle,
    string DailySummaryTitle,
    string Date,
    string Session,
    string Seller,
    string OpeningFloat,
    string ExpectedCash,
    string CountedCash,
    string Variance,
    string VarianceReason,
    string FloatLeft,
    string Remittance,
    string Tickets,
    string NoTickets,
    string SellerSignature,
    string OwnerSignature,
    string CompletedSales,
    string CancelledSales,
    string SalesTotal,
    string CashSales,
    string CashMovements,
    string PaymentMethods,
    string CancelledCashSales = "");

public static class CashReportDocumentBuilder
{
    public static ReceiptDocument BuildRemittanceSlip(
        CashRemittanceSlip slip,
        CashReportLabels labels,
        int columns)
    {
        ArgumentNullException.ThrowIfNull(slip);
        ArgumentNullException.ThrowIfNull(labels);
        ValidateColumns(columns);
        var blocks = new List<ReceiptBlock>
        {
            new ReceiptTextBlock(
                labels.RemittanceSlipTitle,
                ReceiptTextAlignment.Center,
                ReceiptTextStyle.Emphasis),
            new ReceiptColumnsBlock(
                labels.Date,
                slip.BusinessDate.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture)),
            new ReceiptColumnsBlock(labels.Session, slip.CashSessionId.ToString(CultureInfo.InvariantCulture)),
            new ReceiptColumnsBlock(labels.Seller, slip.SellerDisplayName),
            new ReceiptSeparatorBlock(),
            Amount(labels.OpeningFloat, slip.OpeningFloatAr),
            Amount(labels.ExpectedCash, slip.ExpectedCashAr),
            Amount(labels.CountedCash, slip.CountedCashAr),
            Amount(labels.Variance, slip.VarianceAr)
        };
        if (!string.IsNullOrWhiteSpace(slip.VarianceReason))
        {
            blocks.Add(new ReceiptTextBlock($"{labels.VarianceReason} : {slip.VarianceReason.Trim()}"));
        }

        blocks.Add(Amount(labels.FloatLeft, slip.FloatLeftAr));
        blocks.Add(Amount(labels.Remittance, slip.RemittanceAr, ReceiptTextStyle.Emphasis));
        blocks.Add(new ReceiptSeparatorBlock());
        blocks.Add(new ReceiptTextBlock(labels.Tickets, Style: ReceiptTextStyle.Emphasis));
        blocks.AddRange(slip.TicketNumbers.Count > 0
            ? slip.TicketNumbers.Select(ticket => new ReceiptTextBlock(ticket))
            : [new ReceiptTextBlock(labels.NoTickets)]);
        blocks.Add(new ReceiptSeparatorBlock());
        AddSignature(blocks, labels.SellerSignature);
        AddSignature(blocks, labels.OwnerSignature);
        return new ReceiptDocument(columns, blocks);
    }

    public static ReceiptDocument BuildDailySummary(
        CashJournalSummary summary,
        DateOnly businessDate,
        CashReportLabels labels,
        int columns)
    {
        ArgumentNullException.ThrowIfNull(summary);
        ArgumentNullException.ThrowIfNull(labels);
        ValidateColumns(columns);
        var blocks = new List<ReceiptBlock>
        {
            new ReceiptTextBlock(
                labels.DailySummaryTitle,
                ReceiptTextAlignment.Center,
                ReceiptTextStyle.Emphasis),
            new ReceiptColumnsBlock(
                labels.Date,
                businessDate.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture)),
            new ReceiptSeparatorBlock(),
            new ReceiptColumnsBlock(labels.CompletedSales, summary.CompletedSalesCount.ToString(CultureInfo.InvariantCulture)),
            new ReceiptColumnsBlock(labels.CancelledSales, summary.CancelledSalesCount.ToString(CultureInfo.InvariantCulture)),
            Amount(labels.SalesTotal, summary.CompletedSalesTotalAr, ReceiptTextStyle.Emphasis),
            Amount(labels.CashSales, summary.CashSalesAr),
            new ReceiptTextBlock(labels.PaymentMethods, Style: ReceiptTextStyle.Emphasis)
        };
        blocks.AddRange(summary.OtherPaymentsAr
            .OrderBy(payment => payment.Key, StringComparer.Ordinal)
            .Select(payment => Amount(payment.Key, payment.Value)));
        if (summary.CancelledCashSalesAr != 0 && !string.IsNullOrWhiteSpace(labels.CancelledCashSales))
        {
            blocks.Add(Amount(labels.CancelledCashSales, summary.CancelledCashSalesAr));
        }

        blocks.Add(Amount(labels.CashMovements, summary.CashMovementsAr));
        blocks.Add(Amount(labels.ExpectedCash, summary.ExpectedCashAr, ReceiptTextStyle.Emphasis));
        return new ReceiptDocument(columns, blocks);
    }

    private static ReceiptColumnsBlock Amount(
        string label,
        long amountAr,
        ReceiptTextStyle style = ReceiptTextStyle.Normal) =>
        new(label, MoneyFormatter.FormatAriary(amountAr), style);

    private static void AddSignature(List<ReceiptBlock> blocks, string label)
    {
        blocks.Add(new ReceiptTextBlock(label));
        blocks.Add(new ReceiptTextBlock("________________________"));
    }

    private static void ValidateColumns(int columns)
    {
        if (columns is < 20 or > 64)
        {
            throw new ArgumentOutOfRangeException(nameof(columns));
        }
    }
}
