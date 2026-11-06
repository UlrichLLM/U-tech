using System.Text;

namespace UTech.Infrastructure.Printing;

public sealed record ReceiptCodePage(int EscPosIndex, int DotNetCodePage)
{
    public Encoding CreateEncoding()
    {
        if (EscPosIndex is < 0 or > byte.MaxValue)
        {
            throw new ArgumentOutOfRangeException(nameof(EscPosIndex));
        }

        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
        var encoding = Encoding.GetEncoding(
            DotNetCodePage,
            new EncoderReplacementFallback("?"),
            new DecoderReplacementFallback("?"));
        if (!encoding.IsSingleByte)
        {
            throw new ArgumentException("ESC/POS receipt code pages must be single-byte encodings.", nameof(DotNetCodePage));
        }

        return encoding;
    }
}
