namespace UTech.Application.Features.Sales;

public sealed record HeldCartLine(
    long VariantId,
    int Quantity,
    int DiscountBasisPoints,
    long DiscountAmountAr,
    string ProductName = "",
    string VariantName = "",
    long RetailUnitPriceAr = 0,
    long WholesaleUnitPriceAr = 0,
    int QuantityOnHand = 0)
{
    public long ProductId { get; init; }
}

public sealed record HeldCart(
    Guid Id,
    IReadOnlyList<HeldCartLine> Lines,
    int GlobalDiscountBasisPoints,
    long GlobalDiscountAmountAr,
    DateTime HeldAtUtc);

public sealed class HeldCartStore
{
    private readonly List<HeldCart> _carts = [];

    public void Hold(HeldCart cart)
    {
        ArgumentNullException.ThrowIfNull(cart);
        _carts.Add(cart with { Lines = cart.Lines.ToArray() });
    }

    public IReadOnlyList<HeldCart> List() =>
        _carts.Select(cart => cart with { Lines = cart.Lines.ToArray() }).ToArray();

    public HeldCart? Take(Guid id)
    {
        var index = _carts.FindIndex(cart => cart.Id == id);
        if (index < 0)
        {
            return null;
        }

        var cart = _carts[index];
        _carts.RemoveAt(index);
        return cart with { Lines = cart.Lines.ToArray() };
    }

    public void Clear() => _carts.Clear();
}
