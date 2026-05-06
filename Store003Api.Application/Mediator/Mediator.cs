using System.Collections.Concurrent;
using Microsoft.Extensions.DependencyInjection;

namespace Store003Api.Application.Mediator;

/// <summary>
/// Default mediator implementation. Resolves the appropriate handler from the DI container
/// and executes the registered pipeline behaviors in order before invoking the handler.
/// </summary>
public sealed class Mediator : IMediator
{
    private readonly IServiceProvider _serviceProvider;
    private static readonly ConcurrentDictionary<Type, object> _wrapperCache = new();

    public Mediator(IServiceProvider serviceProvider) => _serviceProvider = serviceProvider;

    public Task<TResponse> Send<TResponse>(IRequest<TResponse> request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        var requestType = request.GetType();

        var wrapper = (RequestHandlerWrapper<TResponse>)_wrapperCache.GetOrAdd(
            requestType,
            t => (object)Activator.CreateInstance(
                typeof(RequestHandlerWrapperImpl<,>).MakeGenericType(t, typeof(TResponse)))!);

        return wrapper.Handle(request, _serviceProvider, cancellationToken);
    }
}

/// <summary>
/// Non-generic base wrapper used to store instances in the cache without knowing TRequest at compile time.
/// </summary>
internal abstract class RequestHandlerWrapper<TResponse>
{
    public abstract Task<TResponse> Handle(
        IRequest<TResponse> request,
        IServiceProvider serviceProvider,
        CancellationToken cancellationToken);
}

/// <summary>
/// Closed-generic wrapper that resolves the handler and builds the behavior pipeline at runtime.
/// Created once per request type and cached.
/// </summary>
internal sealed class RequestHandlerWrapperImpl<TRequest, TResponse> : RequestHandlerWrapper<TResponse>
    where TRequest : IRequest<TResponse>
{
    public override async Task<TResponse> Handle(
        IRequest<TResponse> request,
        IServiceProvider serviceProvider,
        CancellationToken cancellationToken)
    {
        var handler = serviceProvider.GetRequiredService<IRequestHandler<TRequest, TResponse>>();

        // Build pipeline: behaviors are applied in reverse so the first registered runs outermost.
        var behaviors = serviceProvider
            .GetServices<IPipelineBehavior<TRequest, TResponse>>()
            .Reverse()
            .ToList();

        RequestHandlerDelegate<TResponse> pipeline = () =>
            handler.Handle((TRequest)request, cancellationToken);

        foreach (var behavior in behaviors)
        {
            var next = pipeline;
            var current = behavior;
            pipeline = () => current.Handle((TRequest)request, next, cancellationToken);
        }

        return await pipeline();
    }
}
