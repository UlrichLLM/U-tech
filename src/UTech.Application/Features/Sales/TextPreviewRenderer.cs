using System.Text;

namespace UTech.Application.Features.Sales;

public static class TextPreviewRenderer
{
    public static string Render(ReceiptDocument document)
    {
        ArgumentNullException.ThrowIfNull(document);
        if (document.Columns is < 20 or > 64)
        {
            throw new ArgumentOutOfRangeException(nameof(document));
        }

        var result = new StringBuilder();
        foreach (var block in document.Blocks)
        {
            switch (block)
            {
                case ReceiptTextBlock text:
                    foreach (var line in text.Text.Split('\n'))
                    {
                        AppendLine(result, Align(line.TrimEnd('\r'), text.Alignment, document.Columns));
                    }

                    break;
                case ReceiptColumnsBlock columns:
                    AppendLine(result, FormatColumns(columns.Left, columns.Right, document.Columns));
                    break;
                case ReceiptSeparatorBlock:
                    AppendLine(result, new string('-', document.Columns));
                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(document), "The receipt contains an unknown block.");
            }
        }

        return result.ToString();
    }

    private static string FormatColumns(string left, string right, int width)
    {
        var rightText = FitFromStart(right, width);
        var availableLeft = Math.Max(0, width - rightText.Length - 1);
        var leftText = FitFromEnd(left, availableLeft);
        return leftText.PadRight(width - rightText.Length) + rightText;
    }

    private static string Align(string text, ReceiptTextAlignment alignment, int width)
    {
        var fitted = Wrap(text, width);
        return alignment switch
        {
            ReceiptTextAlignment.Left => string.Join(Environment.NewLine, fitted),
            ReceiptTextAlignment.Center => string.Join(
                Environment.NewLine,
                fitted.Select(line => line.PadLeft((width + line.Length) / 2))),
            ReceiptTextAlignment.Right => string.Join(
                Environment.NewLine,
                fitted.Select(line => line.PadLeft(width))),
            _ => throw new ArgumentOutOfRangeException(nameof(alignment))
        };
    }

    private static List<string> Wrap(string text, int width)
    {
        var words = text.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        var lines = new List<string>();
        var current = new StringBuilder();
        foreach (var word in words)
        {
            var remaining = word;
            while (remaining.Length > width)
            {
                if (current.Length > 0)
                {
                    lines.Add(current.ToString());
                    current.Clear();
                }

                lines.Add(remaining[..width]);
                remaining = remaining[width..];
            }

            if (remaining.Length == 0)
            {
                continue;
            }

            if (current.Length > 0 && current.Length + 1 + remaining.Length > width)
            {
                lines.Add(current.ToString());
                current.Clear();
            }

            if (current.Length > 0)
            {
                current.Append(' ');
            }

            current.Append(remaining);
        }

        if (current.Length > 0 || lines.Count == 0)
        {
            lines.Add(current.ToString());
        }

        if (lines.Count <= 2)
        {
            return lines;
        }

        var secondLine = lines[1];
        var truncated = secondLine.Length == width
            ? secondLine[..^1] + "…"
            : secondLine + "…";
        return [lines[0], truncated];
    }

    private static string FitFromStart(string text, int width) =>
        text.Length <= width ? text : text[..width];

    private static string FitFromEnd(string text, int width)
    {
        if (width <= 0)
        {
            return string.Empty;
        }

        return text.Length <= width ? text : text[..width];
    }

    private static void AppendLine(StringBuilder output, string line) =>
        output.AppendLine(line);
}
