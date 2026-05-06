using Store003Api.Domain.Primitives;

namespace Store003Api.Application.Abstractions;

/// <summary>
/// Handles a specific domain event after it has been persisted.
/// Register implementations in the DI container — they are discovered and invoked
/// automatically by <c>IDomainEventDispatcher</c> after <c>SaveChangesAsync</c>.
/// </summary>
public interface IDomainEventHandler<TDomainEvent>
    where TDomainEvent : IDomainEvent
{
    Task Handle(TDomainEvent domainEvent, CancellationToken cancellationToken);
}
