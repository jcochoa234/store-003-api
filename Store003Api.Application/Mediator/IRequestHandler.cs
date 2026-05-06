namespace Store003Api.Application.Mediator;

/// <summary>
/// Defines a handler for a request of type <typeparamref name="TRequest"/> that returns <typeparamref name="TResponse"/>.
/// </summary>
public interface IRequestHandler<TRequest, TResponse>
    where TRequest : IRequest<TResponse>
{
    Task<TResponse> Handle(TRequest request, CancellationToken cancellationToken);
}
