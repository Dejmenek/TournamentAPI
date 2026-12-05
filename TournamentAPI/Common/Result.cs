namespace TournamentAPI.Common;

public class Result
{
    protected Result(bool isSuccess, Error error)
    {
        if (error is null)
        {
            throw new ArgumentException("A result needs an error value; use Error.None for success.", nameof(error));
        }

        if (isSuccess && error != Error.None)
        {
            throw new ArgumentException("A successful result cannot carry an error.", nameof(error));
        }

        if (!isSuccess && error == Error.None)
        {
            throw new ArgumentException("A failed result must carry an error.", nameof(error));
        }

        IsSuccess = isSuccess;
        Error = error;
    }

    public bool IsSuccess { get; }

    public bool IsFailure => !IsSuccess;

    public Error Error { get; }

    public static Result Success() => new(true, Error.None);

    public static Result Failure(Error error) => new(false, error);
}

public sealed class Result<T> : Result
{
    private readonly T? _value;

    private Result(T? value, bool isSuccess, Error error)
        : base(isSuccess, error)
    {
        _value = value;
    }

    public T Value => IsSuccess
        ? _value!
        : throw new InvalidOperationException("The value of a failed result cannot be accessed.");

    public static Result<T> Success(T value)
    {
        ArgumentNullException.ThrowIfNull(value);

        return new(value, true, Error.None);
    }

    public static new Result<T> Failure(Error error) => new(default, false, error);

    public static implicit operator Result<T>(T? value) =>
        value is null ? Failure(Error.NullValue) : Success(value);
}
