using Serilog.Context;

namespace Store003Api.Api.Middleware;

/// <summary>
/// Reads the <c>X-Correlation-ID</c> header from incoming requests (or generates a new GUID if absent),
/// adds it to the Serilog log context and echoes it back in the response header.
/// This enables end-to-end request tracing across services and log aggregators.
/// </summary>
public sealed class CorrelationIdMiddleware
{
    public const string HeaderName = "X-Correlation-ID";

    private readonly RequestDelegate _next;

    public CorrelationIdMiddleware(RequestDelegate next) => _next = next;

    public async Task InvokeAsync(HttpContext context)
    {
        var correlationId = context.Request.Headers[HeaderName].FirstOrDefault()
                            ?? Guid.NewGuid().ToString();

        // Store in Items so downstream code can read it if needed
        context.Items[HeaderName] = correlationId;

        // Echo back to the caller
        context.Response.OnStarting(() =>
        {
            context.Response.Headers[HeaderName] = correlationId;
            return Task.CompletedTask;
        });

        using (LogContext.PushProperty("CorrelationId", correlationId))
        {
            await _next(context);
        }
    }
}
