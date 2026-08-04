using System.Security.Claims;

namespace EnterpriseDeveloperPortal.Application.Common.Interfaces;

/// <summary>
/// Represents the outcome of an authentication or registration operation.
/// On success <see cref="Principal"/> contains the caller's identity and role claims.
/// On failure <see cref="ErrorMessage"/> contains a user-facing description.
/// </summary>
public sealed class AuthResult
{
    /// <summary>Whether the operation completed successfully.</summary>
    public bool Succeeded { get; private init; }

    /// <summary>User-facing error description; <c>null</c> when <see cref="Succeeded"/> is <c>true</c>.</summary>
    public string? ErrorMessage { get; private init; }

    /// <summary>Authenticated identity; <c>null</c> when <see cref="Succeeded"/> is <c>false</c>.</summary>
    public ClaimsPrincipal? Principal { get; private init; }

    private AuthResult() { }

    /// <summary>Creates a successful result carrying the given <paramref name="principal"/>.</summary>
    public static AuthResult Success(ClaimsPrincipal principal) =>
        new() { Succeeded = true, Principal = principal };

    /// <summary>Creates a failed result with a user-facing <paramref name="error"/> message.</summary>
    public static AuthResult Failure(string error) =>
        new() { Succeeded = false, ErrorMessage = error };
}
