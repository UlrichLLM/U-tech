namespace UTech.Domain.Cash;

public sealed record CashDenominationCount(long DenominationAr, int Count);

public static class CashDenominationCalculator
{
    public static IReadOnlyList<long> BanknoteDenominationsAr { get; } =
        [20_000, 10_000, 5_000, 2_000, 1_000, 500, 200, 100];

    public static long CalculateTotal(IReadOnlyCollection<CashDenominationCount> counts)
    {
        ArgumentNullException.ThrowIfNull(counts);
        var denominations = new HashSet<long>();
        var total = 0L;
        foreach (var item in counts)
        {
            ArgumentOutOfRangeException.ThrowIfNegativeOrZero(item.DenominationAr);
            ArgumentOutOfRangeException.ThrowIfNegative(item.Count);
            if (!BanknoteDenominationsAr.Contains(item.DenominationAr))
            {
                throw new ArgumentOutOfRangeException(nameof(counts));
            }

            if (!denominations.Add(item.DenominationAr))
            {
                throw new ArgumentException("Each denomination can only be counted once.", nameof(counts));
            }

            total = checked(total + checked(item.DenominationAr * item.Count));
        }

        return total;
    }
}
