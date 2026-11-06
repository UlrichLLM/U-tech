namespace UTech.Domain.Common;

public readonly record struct Money
{
    private Money(long ariary)
    {
        Ariary = ariary;
    }

    public long Ariary { get; }

    public static Money Zero => new(0);

    public static Money FromAriary(long ariary) => new(ariary);

    public Money ApplyPercent(int basisPoints)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(basisPoints);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(basisPoints, 10_000);

        var amount = (Int128)Ariary * basisPoints;
        var rounded = amount >= 0
            ? (amount + 5_000) / 10_000
            : -((-amount + 5_000) / 10_000);

        return new Money(checked((long)rounded));
    }

    public static Money operator +(Money left, Money right) =>
        new(checked(left.Ariary + right.Ariary));

    public static Money operator -(Money left, Money right) =>
        new(checked(left.Ariary - right.Ariary));
}
