using Store003Api.Domain.Enums;

namespace Store003Api.Domain.Primitives;

/// <summary>
/// Base class for all domain entities. Provides identity, audit timestamps, and soft delete.
/// If the entity needs to raise domain events, inherit <see cref="AggregateRoot"/> instead.
/// </summary>
public abstract class Entity
{
    public Guid Id { get; protected set; }
    public StatusDataPolicy Status { get; protected set; } = StatusDataPolicy.Active;
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }

    protected Entity(Guid id) => Id = id;
    protected Entity() { }

    public void SoftDelete() => Status = StatusDataPolicy.Deleted;
}
