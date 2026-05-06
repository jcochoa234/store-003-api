using Store003Api.Domain.Primitives;

namespace Store003Api.Application.Abstractions;

/// <summary>
/// Dispatches domain events to their registered handlers after persistence.
/// </summary>
public interface IDomainEventDispatcher
{
    Task DispatchAsync(IDomainEvent domainEvent, CancellationToken cancellationToken = default);
}
