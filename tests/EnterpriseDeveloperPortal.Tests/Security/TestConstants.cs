namespace EnterpriseDeveloperPortal.Tests.Security;

/// <summary>
/// Constants shared across all security test factories and helpers.
/// Using a single JWT secret ensures that environment-variable writes from multiple
/// test factories in the same process do not conflict with each other.
/// </summary>
internal static class TestConstants
{
    /// <summary>
    /// JWT signing secret used by every test factory and every token-builder helper.
    /// Must be ≥ 32 characters to pass Program.cs startup validation.
    /// </summary>
    public const string JwtSecret = "shared-test-jwt-secret-aabbcc11-must-be-32ch";

    /// <summary>Dummy connection string supplied to satisfy startup null-checks.</summary>
    public const string ConnectionString =
        "Server=localhost;Database=TestDb;TrustServerCertificate=True;UserId=sa;Password=test";
}
