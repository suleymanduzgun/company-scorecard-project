namespace Scorecard.Domain.Common;

public enum ErrorCode
{
    Validation,
    Unauthorized,
    Forbidden,
    NotFound,
    Conflict,
    LockedOut,
    ProviderNotConfigured
}

public sealed record DomainError(ErrorCode Code, string Message);

public sealed class Result<T>
{
    public bool IsSuccess { get; }
    public T? Value { get; }
    public DomainError? Error { get; }

    private Result(bool isSuccess, T? value, DomainError? error)
    {
        IsSuccess = isSuccess;
        Value = value;
        Error = error;
    }

    public static Result<T> Success(T value) => new(true, value, null);

    public static Result<T> Failure(ErrorCode code, string message) =>
        new(false, default, new DomainError(code, message));
}

public sealed class Result
{
    public bool IsSuccess { get; }
    public DomainError? Error { get; }

    private Result(bool isSuccess, DomainError? error)
    {
        IsSuccess = isSuccess;
        Error = error;
    }

    public static Result Success() => new(true, null);

    public static Result Failure(ErrorCode code, string message) =>
        new(false, new DomainError(code, message));
}
