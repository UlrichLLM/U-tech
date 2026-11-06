namespace UTech.Domain.Common;

public sealed class Result
{
    private readonly Error? _error;

    private Result()
    {
        IsSuccess = true;
    }

    private Result(Error error)
    {
        _error = error;
    }

    public bool IsSuccess { get; }

    public Error Error => _error
        ?? throw new InvalidOperationException("A successful result has no error.");

    public static Result Success() => new();

    public static Result Failure(Error error) => new(error);
}

public sealed class Result<T>
{
    private readonly T? _value;
    private readonly Error? _error;

    private Result(T value)
    {
        _value = value;
        IsSuccess = true;
    }

    private Result(Error error)
    {
        _error = error;
    }

    public bool IsSuccess { get; }

    public T Value => IsSuccess
        ? _value!
        : throw new InvalidOperationException("A failed result has no value.");

    public Error Error => _error
        ?? throw new InvalidOperationException("A successful result has no error.");

#pragma warning disable CA1000 // Generic result factories keep value construction typed (M0-05).
    public static Result<T> Success(T value) => new(value);

    public static Result<T> Failure(Error error) => new(error);
#pragma warning restore CA1000
}
