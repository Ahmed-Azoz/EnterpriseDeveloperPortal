using System.Diagnostics;
using EnterpriseDeveloperPortal.Application.Common.Interfaces;
using MediatR;
using Microsoft.Extensions.Logging;

namespace EnterpriseDeveloperPortal.Application.Behaviors;

/// <summary>
/// MediatR pipeline behavior that records structured telemetry for every command and query:
/// request name, caller user ID, execution duration, and success/failure outcome.
/// All properties are logged as named placeholders so structured log sinks can index them.
/// Registered globally via <c>AddApplication</c> so it wraps every handler in the Application layer.
/// </summary>
/// <typeparam name="TRequest">The MediatR request type being handled.</typeparam>
/// <typeparam name="TResponse">The response type returned by the handler.</typeparam>
public class LoggingBehavior<TRequest, TResponse> : IPipelineBehavior<TRequest, TResponse>
    where TRequest : IRequest<TResponse>
{
    private readonly ILogger<LoggingBehavior<TRequest, TResponse>> _logger;
    private readonly ICurrentUserService _currentUserService;

    /// <summary>Initialises the behavior with the scoped logger and current-user accessor.</summary>
    public LoggingBehavior(
        ILogger<LoggingBehavior<TRequest, TResponse>> logger,
        ICurrentUserService currentUserService)
    {
        _logger             = logger;
        _currentUserService = currentUserService;
    }

    /// <inheritdoc />
    public async Task<TResponse> Handle(
        TRequest                          request,
        RequestHandlerDelegate<TResponse> next,
        CancellationToken                 cancellationToken)
    {
        var requestName = typeof(TRequest).Name;
        var userId      = _currentUserService.UserId?.ToString() ?? "anonymous";

        var sw = Stopwatch.StartNew();
        try
        {
            var response = await next();
            sw.Stop();

            _logger.LogInformation(
                "Handled {RequestName} for {UserId} in {DurationMs}ms — IsSuccess={IsSuccess}",
                requestName, userId, sw.ElapsedMilliseconds, true);

            return response;
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            sw.Stop();

            _logger.LogError(ex,
                "Request {RequestName} for {UserId} failed after {DurationMs}ms — IsSuccess={IsSuccess}",
                requestName, userId, sw.ElapsedMilliseconds, false);

            throw;
        }
    }
}
