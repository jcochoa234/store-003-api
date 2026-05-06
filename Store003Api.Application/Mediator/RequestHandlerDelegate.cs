namespace Store003Api.Application.Mediator;

/// <summary>
/// Delegate representing the next step in the pipeline or the final handler invocation.
/// </summary>
public delegate Task<TResponse> RequestHandlerDelegate<TResponse>();
