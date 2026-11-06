using System.Text;

namespace UTech.Infrastructure.Printing;

public static class ReceiptTextSanitizer
{
    public const int MaximumTextLength = 4096;

    public static string Sanitize(string text, Encoding encoding, int maximumLength)
    {
        ArgumentNullException.ThrowIfNull(text);
        ArgumentNullException.ThrowIfNull(encoding);
        ArgumentOutOfRangeException.ThrowIfNegative(maximumLength);

        var normalized = NormalizeWhitespace(text);
        if (normalized.Length > maximumLength)
        {
            normalized = normalized[..maximumLength];
        }

        var safeEncoding = Encoding.GetEncoding(
            encoding.CodePage,
            new EncoderReplacementFallback("?"),
            new DecoderReplacementFallback("?"));
        return safeEncoding.GetString(safeEncoding.GetBytes(normalized));
    }

    private static string NormalizeWhitespace(string text)
    {
        var normalizedNewlines = text.Replace("\r\n", "\n", StringComparison.Ordinal)
            .Replace('\r', '\n');
        var result = new StringBuilder(normalizedNewlines.Length);
        var hasPendingSpace = false;

        foreach (var character in normalizedNewlines)
        {
            if (character == '\n')
            {
                TrimTrailingSpace(result);
                result.Append('\n');
                hasPendingSpace = false;
                continue;
            }

            if (char.IsControl(character))
            {
                continue;
            }

            if (char.IsWhiteSpace(character))
            {
                hasPendingSpace = result.Length > 0 && result[^1] != '\n';
                continue;
            }

            if (hasPendingSpace)
            {
                result.Append(' ');
                hasPendingSpace = false;
            }

            result.Append(character);
        }

        TrimTrailingSpace(result);
        return result.ToString().Trim('\n');
    }

    private static void TrimTrailingSpace(StringBuilder text)
    {
        if (text.Length > 0 && text[^1] == ' ')
        {
            text.Length--;
        }
    }
}
