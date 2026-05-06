using Microsoft.Extensions.Logging;
using Store003Api.Application.Abstractions;
using Store003Api.Domain.Entities.Events;

namespace Store003Api.Application.Features.Products.Events;

/// <summary>
/// Example domain event handler: logs the product creation.
/// Replace or extend this to send notifications, update read models, or publish integration events.
/// </summary>
public sealed class ProductCreatedDomainEventHandler : IDomainEventHandler<ProductCreatedDomainEvent>
{
    private readonly ILogger<ProductCreatedDomainEventHandler> _logger;

    public ProductCreatedDomainEventHandler(ILogger<ProductCreatedDomainEventHandler> logger)
        => _logger = logger;

    public Task Handle(ProductCreatedDomainEvent domainEvent, CancellationToken cancellationToken)
    {
        _logger.LogInformation(
            "Product created: {ProductId}. Extend this handler to send notifications or update read models.",
            domainEvent.ProductId);

        return Task.CompletedTask;
    }
}
