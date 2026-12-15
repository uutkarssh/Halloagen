namespace Halloagen.Core;

public sealed record Error(string Code, string Message, bool UserFacing = true);

/// <summary>A lightweight result type used across service boundaries.</summary>
public class Result
{
    public bool Ok { get; }
    public Error? Error { get; }

    protected Result(bool ok, Error? error)
    {
        Ok = ok;
        Error = error;
    }

    public static Result Success() => new(true, null);
    public static Result Failure(string code, string message) => new(false, new Error(code, message));
    public static Result Failure(Error error) => new(false, error);

    public bool IsFailure => !Ok;

    public override string ToString() => Ok ? "OK" : $"{Error?.Code}: {Error?.Message}";
}

public sealed class Result<T> : Result
{
    public T? Value { get; }

    private Result(bool ok, Error? error, T? value) : base(ok, error)
    {
        Value = value;
    }

    public static Result<T> Success(T value) => new(true, null, value);
    public static new Result<T> Failure(string code, string message) => new(false, new Error(code, message), default);
    public static new Result<T> Failure(Error error) => new(false, error, default);
}
