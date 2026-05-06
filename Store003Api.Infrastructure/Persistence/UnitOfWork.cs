using Store003Api.Application.Abstractions;
using Store003Api.Domain.Primitives;
using Store003Api.Domain.Repositories;

namespace Store003Api.Infrastructure.Persistence;

public class UnitOfWork : IUnitOfWork
{
    private readonly ApplicationDbContext _dbContext;
    private readonly IDomainEventDispatcher _dispatcher;

    public UnitOfWork(ApplicationDbContext dbContext, IDomainEventDispatcher dispatcher)
    {
        _dbContext = dbContext;
        _dispatcher = dispatcher;
    }

    public async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        // Collect and clear domain events before saving to prevent re-processing on retry
        var domainEvents = _dbContext.ChangeTracker
            .Entries<AggregateRoot>()
            .Where(e => e.Entity.GetDomainEvents().Any())
            .SelectMany(e => e.Entity.GetDomainEvents())
            .ToList();

        _dbContext.ChangeTracker
            .Entries<AggregateRoot>()
            .ToList()
            .ForEach(e => e.Entity.ClearDomainEvents());

        var result = await _dbContext.SaveChangesAsync(cancellationToken);

        // Dispatch domain events after successful persistence (transactional outbox alternative)
        foreach (var domainEvent in domainEvents)
            await _dispatcher.DispatchAsync(domainEvent, cancellationToken);

        return result;
    }
}
