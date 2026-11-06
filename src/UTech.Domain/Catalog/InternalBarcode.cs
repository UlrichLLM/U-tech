using System.Globalization;
using System.Text.RegularExpressions;
using UTech.Domain.Common;

namespace UTech.Domain.Catalog;

public sealed record InternalBarcode
{
    private static readonly Regex PayloadPattern = new(
        @"^\d{12}$",
        RegexOptions.CultureInvariant | RegexOptions.NonBacktracking);
    private static readonly Regex BarcodePattern = new(
        @"^\d{13}$",
        RegexOptions.CultureInvariant | RegexOptions.NonBacktracking);

    private InternalBarcode(string value)
    {
        Value = value;
    }

    public string Value { get; }

    public static Result<InternalBarcode> FromPayload(string payload)
    {
        ArgumentNullException.ThrowIfNull(payload);

        if (!PayloadPattern.IsMatch(payload))
        {
            return Result<InternalBarcode>.Failure(
                new Error("Catalog.Barcode.InvalidPayload", "La donnée du code-barres est invalide."));
        }

        return Result<InternalBarcode>.Success(new InternalBarcode(
            string.Concat(payload, CalculateCheckDigit(payload).ToString(CultureInfo.InvariantCulture))));
    }

    public static Result<InternalBarcode> Parse(string value)
    {
        ArgumentNullException.ThrowIfNull(value);

        if (!BarcodePattern.IsMatch(value)
            || CalculateCheckDigit(value[..12]).ToString(CultureInfo.InvariantCulture) != value[12..])
        {
            return Result<InternalBarcode>.Failure(
                new Error("Catalog.Barcode.Invalid", "Le code-barres EAN-13 est invalide."));
        }

        return Result<InternalBarcode>.Success(new InternalBarcode(value));
    }

    private static int CalculateCheckDigit(string payload)
    {
        var sum = 0;
        for (var index = 0; index < payload.Length; index++)
        {
            var digit = payload[index] - '0';
            sum += digit * (index % 2 == 0 ? 1 : 3);
        }

        return (10 - sum % 10) % 10;
    }
}
