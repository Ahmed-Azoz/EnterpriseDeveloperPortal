using MediatR;

namespace EnterpriseDeveloperPortal.Domain.Events;

public abstract class DomainEventBase : INotification
{
    public DateTime OccurredOn { get; } = DateTime.UtcNow;
}
