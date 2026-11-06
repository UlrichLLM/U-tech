using System.IO;
using System.Text;
using UTech.Application.Features.Sales;
using UTech.Domain.Catalog;

namespace UTech.Infrastructure.Printing;

public static class EscPosRenderer
{
    private const byte Escape = 0x1B;
    private const int MinimumColumns = 20;
    private const int MaximumColumns = 64;

    public static byte[] Render(ReceiptDocument document, ReceiptCodePage codePage)
    {
        ArgumentNullException.ThrowIfNull(document);
        ArgumentNullException.ThrowIfNull(codePage);
        if (document.Columns is < MinimumColumns or > MaximumColumns)
        {
            throw new ArgumentOutOfRangeException(nameof(document));
        }

        var encoding = codePage.CreateEncoding();
        using var output = new MemoryStream();
        WriteBytes(output, Escape, (byte)'@');
        WriteBytes(output, Escape, (byte)'t', checked((byte)codePage.EscPosIndex));

        var currentAlignment = ReceiptTextAlignment.Left;
        var isEmphasized = false;
        foreach (var block in document.Blocks)
        {
            switch (block)
            {
                case ReceiptTextBlock text:
                    SetAlignment(output, ref currentAlignment, text.Alignment);
                    SetEmphasis(output, ref isEmphasized, text.Style == ReceiptTextStyle.Emphasis);
                    foreach (var line in Wrap(
                        Sanitize(text.Text, encoding),
                        document.Columns))
                    {
                        WriteLine(output, encoding, line);
                    }

                    break;
                case ReceiptColumnsBlock columns:
                    SetAlignment(output, ref currentAlignment, ReceiptTextAlignment.Left);
                    SetEmphasis(output, ref isEmphasized, columns.Style == ReceiptTextStyle.Emphasis);
                    WriteLine(output, encoding, FormatColumns(
                        Sanitize(columns.Left, encoding),
                        Sanitize(columns.Right, encoding),
                        document.Columns));
                    break;
                case ReceiptSeparatorBlock:
                    SetAlignment(output, ref currentAlignment, ReceiptTextAlignment.Left);
                    SetEmphasis(output, ref isEmphasized, false);
                    WriteLine(output, encoding, new string('-', document.Columns));
                    break;
                case ReceiptBarcodeBlock barcode:
                    SetAlignment(output, ref currentAlignment, ReceiptTextAlignment.Center);
                    SetEmphasis(output, ref isEmphasized, false);
                    if (!InternalBarcode.Parse(barcode.Ean13).IsSuccess)
                    {
                        throw new ArgumentException("The receipt barcode must be a valid EAN-13.", nameof(document));
                    }

                    WriteBytes(output, 0x1D, (byte)'k', 67, 12);
                    output.Write(Encoding.ASCII.GetBytes(barcode.Ean13[..12]));
                    output.WriteByte((byte)'\n');
                    break;
                case ReceiptCutBlock:
                    SetAlignment(output, ref currentAlignment, ReceiptTextAlignment.Left);
                    SetEmphasis(output, ref isEmphasized, false);
                    WriteBytes(output, 0x1D, (byte)'V', 0);
                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(document), "The receipt contains an unknown block.");
            }
        }

        SetEmphasis(output, ref isEmphasized, false);
        SetAlignment(output, ref currentAlignment, ReceiptTextAlignment.Left);
        return output.ToArray();
    }

    private static string Sanitize(string text, Encoding encoding) =>
        ReceiptTextSanitizer.Sanitize(text, encoding, ReceiptTextSanitizer.MaximumTextLength);

    private static string FormatColumns(string left, string right, int width)
    {
        var rightText = FitFromStart(right, width);
        var availableLeft = Math.Max(0, width - rightText.Length - 1);
        var leftText = FitFromStart(left, availableLeft);
        return leftText.PadRight(width - rightText.Length) + rightText;
    }

    private static string FitFromStart(string text, int width) =>
        text.Length <= width ? text : text[..width];

    private static List<string> Wrap(string text, int width)
    {
        var lines = new List<string>();
        foreach (var sourceLine in text.Split('\n'))
        {
            var words = sourceLine.Split(' ', StringSplitOptions.RemoveEmptyEntries);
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

            if (current.Length > 0 || words.Length == 0)
            {
                lines.Add(current.ToString());
            }
        }

        if (lines.Count <= 2)
        {
            return lines;
        }

        var secondLine = lines[1];
        return [lines[0], secondLine.Length == width
            ? secondLine[..^1] + "…"
            : secondLine + "…"];
    }

    private static void SetAlignment(
        Stream output,
        ref ReceiptTextAlignment current,
        ReceiptTextAlignment alignment)
    {
        if (current == alignment)
        {
            return;
        }

        WriteBytes(output, Escape, (byte)'a', alignment switch
        {
            ReceiptTextAlignment.Left => (byte)0,
            ReceiptTextAlignment.Center => (byte)1,
            ReceiptTextAlignment.Right => (byte)2,
            _ => throw new ArgumentOutOfRangeException(nameof(alignment))
        });
        current = alignment;
    }

    private static void SetEmphasis(Stream output, ref bool current, bool emphasized)
    {
        if (current == emphasized)
        {
            return;
        }

        WriteBytes(output, Escape, (byte)'E', emphasized ? (byte)1 : (byte)0);
        current = emphasized;
    }

    private static void WriteLine(Stream output, Encoding encoding, string text)
    {
        var bytes = encoding.GetBytes(text);
        output.Write(bytes);
        output.WriteByte((byte)'\n');
    }

    private static void WriteBytes(
        Stream output,
        byte first,
        byte second,
        byte? third = null,
        byte? fourth = null)
    {
        output.WriteByte(first);
        output.WriteByte(second);
        if (third is { } value)
        {
            output.WriteByte(value);
        }

        if (fourth is { } finalValue)
        {
            output.WriteByte(finalValue);
        }
    }
}
