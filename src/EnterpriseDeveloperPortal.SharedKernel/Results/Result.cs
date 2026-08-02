namespace EnterpriseDeveloperPortal.SharedKernel.Results;

/// <summary>
/// Represents the outcome of an operation that either succeeds or fails with one or more
/// error messages.  Use the non-generic <see cref="Result"/> for commands that return no
/// value, and <see cref="Result{T}"/> for operations that return data on success.
/// </summary>
public class Result
{
    /// <summary>Gets a value indicating whether the operation succeeded.</summary>
    public bool Succeeded { get; }

    /// <summary>
    /// Gets the error messages accumulated during the operation.
    /// This array is empty when <see cref="Succeeded"/> is <see langword="true"/>.
    /// </summary>
    public string[] Errors { get; }

    /// <summary>Initialises a new result with the given success flag and errors.</summary>
    /// <param name="succeeded">Whether the operation succeeded.</param>
    /// <param name="errors">Zero or more error messages.</param>
    protected Result(bool succeeded, string[] errors)
    {
        Succeeded = succeeded;
        Errors    = errors;
    }

    /// <summary>Creates a successful result with no errors.</summary>
    public static Result Success() => new(true, Array.Empty<string>());

    /// <summary>Creates a failed result carrying the supplied error messages.</summary>
    /// <param name="errors">One or more error messages describing the failure.</param>
    public static Result Failure(params string[] errors) => new(false, errors);
}

/// <summary>
/// Represents the outcome of an operation that returns a value on success.
/// </summary>
/// <typeparam name="T">The type of the value returned when the operation succeeds.</typeparam>
public class Result<T> : Result
{
    /// <summary>
    /// Gets the result value when <see cref="Result.Succeeded"/> is <see langword="true"/>,
    /// or <see langword="default"/> when the operation failed.
    /// </summary>
    public T? Value { get; }

    /// <summary>Initialises a new typed result.</summary>
    protected Result(bool succeeded, T? value, string[] errors) : base(succeeded, errors)
    {
        Value = value;
    }

    /// <summary>Creates a successful result carrying <paramref name="value"/>.</summary>
    /// <param name="value">The value produced by the operation.</param>
    public static Result<T> Success(T value) => new(true, value, Array.Empty<string>());

    /// <summary>Creates a failed result carrying the supplied error messages.</summary>
    /// <param name="errors">One or more error messages describing the failure.</param>
    public new static Result<T> Failure(params string[] errors) => new(false, default, errors);
}
