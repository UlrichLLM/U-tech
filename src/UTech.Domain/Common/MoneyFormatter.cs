using System.Globalization;

namespace UTech.Domain.Common;

public static class MoneyFormatter
{
    public static string Format(Money money) => FormatAriary(money.Ariary);

    public static string FormatAriary(long ariary) =>
        string.Concat(FormatAriaryNumber(ariary), " Ar");

    public static string FormatAriaryNumber(long ariary) =>
        ariary.ToString("N0", CultureInfo.InvariantCulture)
            .Replace(",", "\u00A0", StringComparison.Ordinal);
}
