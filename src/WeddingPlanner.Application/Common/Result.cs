using System.Diagnostics.CodeAnalysis;

namespace WeddingPlanner.Application.Common;

/// <summary>
/// The outcome of a use case that has no value to return (e.g. a delete): either success or an <see cref="Common.Error"/>.
/// </summary>
public sealed class Result
{
    private static readonly Result SuccessResult = new(null);

    private Result(Error? error)
    {
        Error = error;
    }

    [MemberNotNullWhen(false, nameof(Error))]
    public bool IsSuccess => Error is null;

    public Error? Error { get; }

    public static Result Success() => SuccessResult;

    public static Result Failure(Error error) => new(error);

    // Lets a method declared as Task<Result> simply "return error;".
    public static implicit operator Result(Error error) => Failure(error);
}

/// <summary>
/// The outcome of a use case: either a value or an <see cref="Common.Error"/>.
/// Used for expected failures (invalid input, email taken) so they are part of the method signature
/// instead of exceptions. Unexpected failures (database down) still throw.
/// </summary>
public sealed class Result<T>
{
    private readonly T? _value;

    private Result(T value)
    {
        _value = value;
        IsSuccess = true;
    }

    private Result(Error error)
    {
        Error = error;
    }

    [MemberNotNullWhen(false, nameof(Error))]
    public bool IsSuccess { get; }

    public Error? Error { get; }

    public T Value => IsSuccess
        ? _value!
        : throw new InvalidOperationException("Cannot read the value of a failed result.");

    public static Result<T> Success(T value) => new(value);

    public static Result<T> Failure(Error error) => new(error);

    // Lets a method declared as Task<Result<T>> simply "return value;" or "return error;".
    public static implicit operator Result<T>(T value) => Success(value);

    public static implicit operator Result<T>(Error error) => Failure(error);
}
