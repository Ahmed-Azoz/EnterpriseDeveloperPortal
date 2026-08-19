using Xunit;

namespace EnterpriseDeveloperPortal.Tests.Security;

/// <summary>
/// Serializes execution of every test class whose <see cref="WebApplicationFactory{T}"/>-derived
/// fixture mutates the process-wide <c>Jwt__Secret</c> / <c>ConnectionStrings__DefaultConnection</c>
/// environment variables (via <see cref="System.Environment.SetEnvironmentVariable(string, string?)"/>).
/// <para>
/// xUnit runs distinct test classes (each an implicit collection) in parallel by default. Because
/// <c>ApiJwtFallbackFactory</c> temporarily clears <c>Jwt__Secret</c> for the lifetime of its class
/// fixture (restoring it only when the fixture is disposed, i.e. after all tests in that class have
/// run), a host belonging to a different, concurrently-running test class (e.g.
/// <c>PermissionManagementIntegrationTests</c>) could lazily build during that window and pick up the
/// wrong (or missing) secret. That host then signs/validates JWTs with a different key than the test
/// helper used to mint tokens, so JwtBearer authentication fails outright (401) instead of the expected
/// policy-based 403 - a flaky, timing-dependent failure that does not reproduce when the class is run
/// in isolation.
/// </para>
/// Placing all affected classes in this shared, non-parallelized collection guarantees that only one
/// of these environment-mutating fixtures is ever active at a time.
/// </summary>
[CollectionDefinition(Name, DisableParallelization = true)]
public class JwtEnvironmentTestCollection
{
    public const string Name = "JwtEnvironment";
}
