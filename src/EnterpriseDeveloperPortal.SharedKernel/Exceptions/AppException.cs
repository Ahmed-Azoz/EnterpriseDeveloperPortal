namespace EnterpriseDeveloperPortal.SharedKernel.Exceptions;

/// <summary>
/// Base exception for all expected, domain-level application errors.
/// Throw this (or a derived type) when a business rule is violated; the global exception
/// handler maps it to an appropriate HTTP status code rather than a 500.
/// </summary>
public class AppException : Exception
{
    /// <summary>Initialises a new <see cref="AppException"/> with a descriptive message.</summary>
    /// <param name="message">Human-readable description of the error.</param>
    public AppException(string message) : base(message) { }

    /// <summary>Initialises a new <see cref="AppException"/> wrapping an inner exception.</summary>
    /// <param name="message">Human-readable description of the error.</param>
    /// <param name="innerException">The original exception that caused this error.</param>
    public AppException(string message, Exception innerException) : base(message, innerException) { }
}

/// <summary>
/// Thrown when a requested entity cannot be found in the data store.
/// The global exception handler maps this to HTTP 404 Not Found.
/// </summary>
public class NotFoundException : AppException
{
    /// <summary>
    /// Initialises a new <see cref="NotFoundException"/> for the given entity type and key.
    /// </summary>
    /// <param name="entityName">Display name of the entity type (e.g. <c>"Project"</c>).</param>
    /// <param name="key">The key value that was not found.</param>
    public NotFoundException(string entityName, object key)
        : base($"Entity \"{entityName}\" with key ({key}) was not found.") { }
}

/// <summary>
/// Thrown when a unique-constraint violation is detected while persisting a record
/// (e.g. a race-condition duplicate caught by a database unique index).
/// Allows Application-layer handlers to react to this scenario without taking a direct
/// dependency on the underlying data-access technology (EF Core, Dapper, etc.).
/// </summary>
public class DuplicateException : AppException
{
    /// <summary>Initialises a new <see cref="DuplicateException"/> with a descriptive message.</summary>
    public DuplicateException(string message) : base(message) { }

    /// <summary>Initialises a new <see cref="DuplicateException"/> wrapping the underlying provider exception.</summary>
    public DuplicateException(string message, Exception innerException) : base(message, innerException) { }
}
