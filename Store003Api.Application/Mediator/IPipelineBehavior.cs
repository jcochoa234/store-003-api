namespace Store003Api.Application.Mediator;

/// <summary>
/// Pipeline behavior that wraps handler execution, enabling cross-cutting concerns
/// such as validation, logging, or caching.
/// </summary>
public interface IPipelineBehavior<TRequest, TResponse>
    where TRequest : IRequest<TResponse>
{
    Task<TResponse> Handle(TRequest request, RequestHandlerDelegate<TResponse> next, CancellationToken cancellationToken);
}
