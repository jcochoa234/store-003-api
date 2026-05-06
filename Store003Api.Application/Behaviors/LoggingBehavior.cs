using System.Diagnostics;
using Microsoft.Extensions.Logging;
using Store003Api.Application.Abstractions;
using Store003Api.Application.Mediator;

namespace Store003Api.Application.Behaviors;

/// <summary>
/// Pipeline behavior that logs every request with its execution time.
/// Registered as the outermost behavior so it wraps validation + handler.
/// </summary>
public sealed class LoggingBehavior<TRequest, TResponse> : IPipelineBehavior<TRequest, TResponse>
    where TRequest : IRequest<TResponse>
{
    private readonly ILogger<LoggingBehavior<TRequest, TResponse>> _logger;
    private readonly ICurrentUserService _currentUserService;

    public LoggingBehavior(
        ILogger<LoggingBehavior<TRequest, TResponse>> logger,
        ICurrentUserService currentUserService)
    {
        _logger = logger;
        _currentUserService = currentUserService;
    }

    public async Task<TResponse> Handle(
        TRequest request,
        RequestHandlerDelegate<TResponse> next,
        CancellationToken cancellationToken)
    {
        var requestName = typeof(TRequest).Name;
        var userName = _currentUserService.UserName ?? "Anonymous";

        _logger.LogInformation(
            "Handling {RequestName} | User: {UserName}",
            requestName, userName);

        var stopwatch = Stopwatch.StartNew();
        try
        {
            var response = await next();
            stopwatch.Stop();

            _logger.LogInformation(
                "Handled {RequestName} in {ElapsedMs}ms | User: {UserName}",
                requestName, stopwatch.ElapsedMilliseconds, userName);

            return response;
        }
        catch (Exception ex)
        {
            stopwatch.Stop();
            _logger.LogError(ex,
                "Error handling {RequestName} after {ElapsedMs}ms | User: {UserName}",
                requestName, stopwatch.ElapsedMilliseconds, userName);
            throw;
        }
    }
}
