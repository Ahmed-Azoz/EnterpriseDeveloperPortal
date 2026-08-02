using FluentValidation;
using MediatR;
using Microsoft.Extensions.Logging;

namespace EnterpriseDeveloperPortal.Application.Behaviors;

/// <summary>
/// MediatR pipeline behavior that runs all registered FluentValidation validators for a request
/// before the handler is invoked.  If any validator fails, a <see cref="ValidationException"/> is
/// thrown and the handler is never called.
/// Validation failures are logged at <c>LogWarning</c> with the failing field <i>names</i> only —
/// never field values — to avoid logging PII or secrets.
/// Registered globally via <c>AddApplication</c> so it wraps every command and query that has at
/// least one corresponding <see cref="AbstractValidator{T}"/>.
/// </summary>
/// <typeparam name="TRequest">The MediatR request type being validated.</typeparam>
/// <typeparam name="TResponse">The response type returned by the handler.</typeparam>
public class ValidationBehavior<TRequest, TResponse> : IPipelineBehavior<TRequest, TResponse>
    where TRequest : IRequest<TResponse>
{
    private readonly IEnumerable<IValidator<TRequest>> _validators;
    private readonly ILogger<ValidationBehavior<TRequest, TResponse>> _logger;

    /// <summary>Initialises the behavior with all validators and a scoped logger.</summary>
    public ValidationBehavior(
        IEnumerable<IValidator<TRequest>>                    validators,
        ILogger<ValidationBehavior<TRequest, TResponse>>     logger)
    {
        _validators = validators;
        _logger     = logger;
    }

    /// <inheritdoc />
    public async Task<TResponse> Handle(
        TRequest                          request,
        RequestHandlerDelegate<TResponse> next,
        CancellationToken                 cancellationToken)
    {
        if (_validators.Any())
        {
            var context = new ValidationContext<TRequest>(request);

            var failures = (await Task.WhenAll(
                    _validators.Select(v => v.ValidateAsync(context, cancellationToken))))
                .SelectMany(r => r.Errors)
                .Where(f => f is not null)
                .ToList();

            if (failures.Count != 0)
            {
                // Log field names only — never values — to avoid recording PII or secrets.
                var fields = failures
                    .Select(f => f.PropertyName)
                    .Distinct()
                    .Order()
                    .ToArray();

                _logger.LogWarning(
                    "Validation failed for {RequestName}: invalid fields [{FailedFields}]",
                    typeof(TRequest).Name, string.Join(", ", fields));

                throw new ValidationException(failures);
            }
        }

        return await next();
    }
}
