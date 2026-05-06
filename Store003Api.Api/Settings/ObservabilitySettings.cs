namespace Store003Api.Api.Settings;

/// <summary>
/// OpenTelemetry configuration. Bound from the "Observability" section in appsettings.
/// </summary>
public sealed class ObservabilitySettings
{
    public const string SectionName = "Observability";

    /// <summary>Service name that appears in trace/metric backends (Jaeger, Datadog, Azure Monitor).</summary>
    public string ServiceName { get; init; } = "Store003Api.Api";

    /// <summary>
    /// OTLP gRPC endpoint for the collector (e.g., Jaeger, OpenTelemetry Collector, Datadog Agent).
    /// Leave empty to disable OTLP export.
    /// </summary>
    public string OtlpEndpoint { get; init; } = string.Empty;

    /// <summary>
    /// Writes traces to the console. Useful during local development.
    /// Should be false in production.
    /// </summary>
    public bool EnableConsoleExporter { get; init; } = false;
}
