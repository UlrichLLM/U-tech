namespace UTech.Domain.Cash;

public sealed record CashDuePayment(string PaymentMethodName, bool IsCash, long AmountAr);

public sealed record CashDueSummary(
    long CashSalesAr,
    IReadOnlyDictionary<string, long> OtherPaymentsAr,
    long OtherPaymentsTotalAr,
    long CashMovementsAr,
    long ExpectedCashAr,
    long CountedCashAr,
    long VarianceAr,
    long FloatLeftAr,
    long RemittanceAr,
    long? CashSessionId = null,
    DateOnly? BusinessDate = null,
    string? SellerDisplayName = null,
    IReadOnlyList<string>? TicketNumbers = null,
    long OpeningFloatAr = 0);

public sealed record CashJournalSaleInput(
    string TicketNumber,
    DateTime CreatedAtUtc,
    long TotalAr,
    bool IsCancelled,
    IReadOnlyList<CashDuePayment> Payments,
    long SaleId = 0);

public sealed record CashJournalSale(
    string TicketNumber,
    DateTime CreatedAtUtc,
    long TotalAr,
    bool IsCancelled,
    long CashSalesAr,
    IReadOnlyDictionary<string, long> OtherPaymentsAr,
    long CumulativeCashSalesAr,
    long SaleId = 0);

public sealed record CashJournalSummary(
    IReadOnlyList<CashJournalSale> Sales,
    long OpeningFloatAr,
    long CashSalesAr,
    IReadOnlyDictionary<string, long> OtherPaymentsAr,
    long OtherPaymentsTotalAr,
    long CashMovementsAr,
    long ExpectedCashAr,
    int CompletedSalesCount,
    int CancelledSalesCount,
    long CompletedSalesTotalAr,
    long CancelledCashSalesAr = 0);

public static class CashDueCalculator
{
    public static CashJournalSummary CalculateJournal(
        long openingFloatAr,
        IReadOnlyCollection<CashJournalSaleInput> sales,
        IReadOnlyCollection<long> cashMovementsAr)
    {
        ArgumentNullException.ThrowIfNull(sales);
        ArgumentNullException.ThrowIfNull(cashMovementsAr);
        ArgumentOutOfRangeException.ThrowIfNegative(openingFloatAr);

        var rows = new List<CashJournalSale>(sales.Count);
        var otherPayments = new Dictionary<string, long>(StringComparer.Ordinal);
        var cashSalesAr = 0L;
        var cancelledCashSalesAr = 0L;
        var completedSalesTotalAr = 0L;
        var completedSalesCount = 0;
        var cancelledSalesCount = 0;

        foreach (var sale in sales
                     .OrderBy(item => item.CreatedAtUtc)
                     .ThenBy(item => item.TicketNumber, StringComparer.Ordinal))
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(sale.TicketNumber);
            ArgumentOutOfRangeException.ThrowIfNegative(sale.TotalAr);
            ArgumentNullException.ThrowIfNull(sale.Payments);

            var salePayments = CalculatePayments(sale.Payments, nameof(sales));
            var saleCashAr = salePayments.CashSalesAr;
            var saleOtherPayments = salePayments.OtherPaymentsAr;

            if (sale.IsCancelled)
            {
                cancelledSalesCount++;
                cancelledCashSalesAr = checked(cancelledCashSalesAr + saleCashAr);
                saleCashAr = 0;
                saleOtherPayments.Clear();
            }
            else
            {
                completedSalesCount++;
                completedSalesTotalAr = checked(completedSalesTotalAr + sale.TotalAr);
                cashSalesAr = checked(cashSalesAr + saleCashAr);
                foreach (var (method, amount) in saleOtherPayments)
                {
                    otherPayments[method] = checked(otherPayments.GetValueOrDefault(method) + amount);
                }
            }

            rows.Add(new CashJournalSale(
                sale.TicketNumber,
                sale.CreatedAtUtc,
                sale.TotalAr,
                sale.IsCancelled,
                saleCashAr,
                saleOtherPayments,
                cashSalesAr,
                sale.SaleId));
        }

        var otherPaymentsTotalAr = SumAmounts(otherPayments.Values);
        var movementsTotalAr = SumAmounts(cashMovementsAr);

        return new CashJournalSummary(
            rows,
            openingFloatAr,
            cashSalesAr,
            otherPayments,
            otherPaymentsTotalAr,
            movementsTotalAr,
            checked(checked(checked(openingFloatAr + cashSalesAr) + cancelledCashSalesAr) + movementsTotalAr),
            completedSalesCount,
            cancelledSalesCount,
            completedSalesTotalAr,
            cancelledCashSalesAr);
    }

    public static CashDueSummary Calculate(
        long openingFloatAr,
        IReadOnlyCollection<CashDuePayment> payments,
        IReadOnlyCollection<long> cashMovementsAr,
        long countedCashAr,
        long floatLeftAr)
    {
        ArgumentNullException.ThrowIfNull(payments);
        ArgumentNullException.ThrowIfNull(cashMovementsAr);
        ArgumentOutOfRangeException.ThrowIfNegative(openingFloatAr);
        ArgumentOutOfRangeException.ThrowIfNegative(countedCashAr);
        ArgumentOutOfRangeException.ThrowIfNegative(floatLeftAr);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(floatLeftAr, countedCashAr);

        var paymentTotals = CalculatePayments(payments, nameof(payments));
        var otherPayments = paymentTotals.OtherPaymentsAr;
        var otherPaymentsTotalAr = SumAmounts(otherPayments.Values);
        var movementTotalAr = SumAmounts(cashMovementsAr);
        var cashSalesAr = paymentTotals.CashSalesAr;
        var expectedCashAr = checked(checked(openingFloatAr + cashSalesAr) + movementTotalAr);
        return new CashDueSummary(
            cashSalesAr,
            otherPayments,
            otherPaymentsTotalAr,
            movementTotalAr,
            expectedCashAr,
            countedCashAr,
            checked(countedCashAr - expectedCashAr),
            floatLeftAr,
            checked(countedCashAr - floatLeftAr),
            OpeningFloatAr: openingFloatAr);
    }

    private static (long CashSalesAr, Dictionary<string, long> OtherPaymentsAr) CalculatePayments(
        IEnumerable<CashDuePayment> payments,
        string parameterName)
    {
        var otherPayments = new Dictionary<string, long>(StringComparer.Ordinal);
        var cashSalesAr = 0L;
        foreach (var payment in payments)
        {
            if (payment.AmountAr <= 0)
            {
                throw new ArgumentOutOfRangeException(parameterName);
            }

            if (payment.IsCash)
            {
                cashSalesAr = checked(cashSalesAr + payment.AmountAr);
                continue;
            }

            if (string.IsNullOrWhiteSpace(payment.PaymentMethodName))
            {
                throw new ArgumentException(
                    "A non-cash payment must have a payment method name.",
                    parameterName);
            }

            otherPayments[payment.PaymentMethodName] = checked(
                otherPayments.GetValueOrDefault(payment.PaymentMethodName) + payment.AmountAr);
        }

        return (cashSalesAr, otherPayments);
    }

    private static long SumAmounts(IEnumerable<long> amounts) =>
        amounts.Aggregate(0L, (total, amount) => checked(total + amount));
}
