namespace EnterpriseDeveloperPortal.Application.ApiExplorer.Dtos;

/// <summary>
/// The result of executing a GET API call via <c>IApiExecutionService</c>,
/// carrying both the response payload and execution metadata needed for auditing.
/// </summary>
public sealed class ApiExecutionResult
{
    /// <summary>The raw response body returned by the target API.</summary>
    public string?   Body              { get; init; }

    /// <summary>The HTTP status code received.</summary>
    public int       StatusCode        { get; init; }

    /// <summary>Size of the response body in bytes.</summary>
    public long      ResponseSizeBytes { get; init; }

    /// <summary>Wall-clock duration of the HTTP call.</summary>
    public TimeSpan  Duration          { get; init; }

    /// <summary>Whether the call was considered successful (2xx status).</summary>
    public bool      IsSuccess         { get; init; }
}
