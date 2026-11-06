using System.Text.RegularExpressions;
using UTech.Domain.Common;

namespace UTech.Domain.Catalog;

public sealed record Sku
{
    private static readonly Regex Pattern = new(
        @"^[A-Z0-9]+(?:-[A-Z0-9]+){1,4}$",
        RegexOptions.CultureInvariant | RegexOptions.NonBacktracking);

    private Sku(string value)
    {
        Value = value;
    }

    public string Value { get; }

    public static Result<Sku> Create(string value)
    {
        ArgumentNullException.ThrowIfNull(value);

        return Pattern.IsMatch(value)
            ? Result<Sku>.Success(new Sku(value))
            : Result<Sku>.Failure(new Error("Catalog.Sku.Invalid", "Le SKU est invalide."));
    }
}
