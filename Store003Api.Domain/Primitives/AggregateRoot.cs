namespace Store003Api.Domain.Primitives;

/// <summary>
/// Base class for aggregate roots — the top-level entities that own a consistency boundary.
/// Only aggregate roots can raise domain events. If the type has no domain events,
/// inherit <see cref="Entity"/> directly.
/// </summary>
public abstract class AggregateRoot : Entity
{
    private readonly List<IDomainEvent> _domainEvents = new();

    protected AggregateRoot(Guid id) : base(id) { }
    protected AggregateRoot() { }

    public IReadOnlyCollection<IDomainEvent> GetDomainEvents() => _domainEvents.AsReadOnly();

    public void ClearDomainEvents() => _domainEvents.Clear();

    protected void RaiseDomainEvent(IDomainEvent domainEvent) => _domainEvents.Add(domainEvent);
}
