namespace Store003Api.Application.Mediator;

/// <summary>
/// Mediator interface that dispatches a request through the pipeline to its handler.
/// </summary>
public interface IMediator
{
    Task<TResponse> Send<TResponse>(IRequest<TResponse> request, CancellationToken cancellationToken = default);
}
