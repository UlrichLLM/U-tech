namespace UTech.Application.Features.Invoices;

public static class AmountToWordsFr
{
    private static readonly string[] SmallNumbers =
    [
        "zéro", "un", "deux", "trois", "quatre", "cinq", "six", "sept", "huit", "neuf",
        "dix", "onze", "douze", "treize", "quatorze", "quinze", "seize"
    ];

    private static readonly string[] Tens =
    [
        "", "", "vingt", "trente", "quarante", "cinquante", "soixante"
    ];

    private static readonly string[] Scales =
    [
        "", "mille", "million", "milliard", "billion", "billiard",
        "trillion", "trilliard", "quadrillion", "quadrilliard", "quintillion"
    ];

    public static string ToWords(long amountAr)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(amountAr);
        if (amountAr == 0)
        {
            return "zéro Ariary";
        }

        var groups = new List<string>();
        var scale = 0;
        while (amountAr > 0)
        {
            var group = (int)(amountAr % 1_000);
            if (group > 0)
            {
                groups.Add(FormatGroup(group, scale));
            }

            amountAr /= 1_000;
            scale++;
        }

        groups.Reverse();
        return $"{string.Join(" ", groups)} Ariary";
    }

    private static string FormatGroup(int value, int scale)
    {
        if (scale == 1 && value == 1)
        {
            return "mille";
        }

        var words = FormatUnderOneThousand(value);
        if (scale == 0)
        {
            return words;
        }

        var scaleName = Scales[scale];
        if (scale >= 2 && value > 1)
        {
            scaleName += "s";
        }

        return $"{words} {scaleName}";
    }

    private static string FormatUnderOneThousand(int value)
    {
        var parts = new List<string>(2);
        var hundreds = value / 100;
        var remainder = value % 100;
        if (hundreds > 0)
        {
            var hundredText = hundreds == 1 ? "cent" : $"{SmallNumbers[hundreds]} cent";
            if (remainder == 0 && hundreds > 1)
            {
                hundredText += "s";
            }

            parts.Add(hundredText);
        }

        if (remainder > 0)
        {
            parts.Add(FormatUnderOneHundred(remainder));
        }

        return string.Join(" ", parts);
    }

    private static string FormatUnderOneHundred(int value)
    {
        if (value < SmallNumbers.Length)
        {
            return SmallNumbers[value];
        }

        if (value < 20)
        {
            return $"dix-{SmallNumbers[value - 10]}";
        }

        if (value < 70)
        {
            var tens = value / 10;
            var units = value % 10;
            return units switch
            {
                0 => Tens[tens],
                1 => $"{Tens[tens]} et un",
                _ => $"{Tens[tens]}-{SmallNumbers[units]}"
            };
        }

        if (value < 80)
        {
            return value == 71
                ? "soixante et onze"
                : $"soixante-{FormatUnderOneHundred(value - 60)}";
        }

        return value == 80
            ? "quatre-vingts"
            : $"quatre-vingt-{FormatUnderOneHundred(value - 80)}";
    }
}
